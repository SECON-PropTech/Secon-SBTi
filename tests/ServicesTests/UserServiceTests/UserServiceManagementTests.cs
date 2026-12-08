using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NSubstitute;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;

namespace tests.ServicesTests.UserServiceTests;

public class UserServiceManagementTests
{
    private readonly IAuthService _authService = Substitute.For<IAuthService>();

    public UserServiceManagementTests()
    {
        _authService.NormalizeEmail(Arg.Any<string>())
            .Returns(call => call.Arg<string>().Trim().ToLowerInvariant());

        _authService.HashPassword(Arg.Any<string>())
            .Returns(call => $"hashed:{call.Arg<string>()}");
    }

    /**********************CreateAsync*******************/
    [Fact]
    public async Task CreateAsync_WithoutPassword_CreatesInactiveUserAndTrimsNames()
    {
        await using var db = TestDatabase.Create();
        var sut = new UserService(db, _authService);

        var result = await sut.CreateAsync(new CreateUserRequest
        {
            FirstName = "  Anna  ",
            LastName = "  Testsson ",
            Email = "  Anna.Testsson@Secon.se ",
            Password = null
        });

        result.Should().NotBeNull();
        result!.Id.Should().NotBeEmpty();
        result.FirstName.Should().Be("Anna");
        result.LastName.Should().Be("Testsson");
        result.Email.Should().Be("anna.testsson@secon.se");

        var saved = await db.AppUsers.FindAsync(result.Id);
        saved.Should().NotBeNull();
        saved!.FirstName.Should().Be("Anna");
        saved.LastName.Should().Be("Testsson");
        saved.Email.Should().Be("anna.testsson@secon.se");
        saved.PasswordHash.Should().BeNull();

        _authService.DidNotReceive().HashPassword(Arg.Any<string>());
    }

    [Fact]
    public async Task CreateAsync_WithPassword_HashesPasswordAndPersistsUser()
    {
        await using var db = TestDatabase.Create();
        var sut = new UserService(db, _authService);

        var result = await sut.CreateAsync(new CreateUserRequest
        {
            FirstName = "Erik",
            LastName = "Holm",
            Email = "erik@secon.se",
            Password = "Password123!"
        });

        result.Should().NotBeNull();

        var saved = await db.AppUsers.FindAsync(result!.Id);
        saved.Should().NotBeNull();
        saved!.PasswordHash.Should().Be("hashed:Password123!");
        _authService.Received(1).HashPassword("Password123!");
    }

    [Fact]
    public async Task CreateAsync_WhenNormalizedEmailAlreadyExists_ReturnsNull()
    {
        await using var db = TestDatabase.Create();
        db.AppUsers.Add(UserServiceTestHelper.CreateUser(email: "anna@secon.se"));
        await db.SaveChangesAsync();

        var sut = new UserService(db, _authService);

        var result = await sut.CreateAsync(new CreateUserRequest
        {
            FirstName = "Anna",
            LastName = "Ny",
            Email = " ANNA@SECON.SE ",
            Password = "Password123!"
        });

        result.Should().BeNull();
        (await db.AppUsers.CountAsync()).Should().Be(1);
        _authService.DidNotReceive().HashPassword(Arg.Any<string>());
    }

    [Fact]
    public async Task CreateAsync_OnUniqueViolationDuringSave_ReturnsNull()
    {
        await using var db = UserServiceTestHelper.CreateThrowingDb();
        db.SaveException = UserServiceTestHelper.CreatePostgresUpdateException(PostgresErrorCodes.UniqueViolation);

        var sut = new UserService(db, _authService);

        var result = await sut.CreateAsync(new CreateUserRequest
        {
            FirstName = "Anna",
            LastName = "Testsson",
            Email = "anna@secon.se"
        });

        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_OnOtherDbUpdateException_Rethrows()
    {
        await using var db = UserServiceTestHelper.CreateThrowingDb();
        db.SaveException = UserServiceTestHelper.CreatePostgresUpdateException(PostgresErrorCodes.ConnectionFailure);

        var sut = new UserService(db, _authService);

        var act = () => sut.CreateAsync(new CreateUserRequest
        {
            FirstName = "Anna",
            LastName = "Testsson",
            Email = "anna@secon.se"
        });

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    /**********************UpdateAsync*******************/
    [Fact]
    public async Task UpdateAsync_WhenUserMissing_ReturnsNotFound()
    {
        await using var db = TestDatabase.Create();
        var sut = new UserService(db, _authService);

        var outcome = await sut.UpdateAsync(Guid.NewGuid(), new UpdateUserRequest
        {
            FirstName = "Anna",
            LastName = "Testsson",
            Email = "anna@secon.se"
        });

        outcome.Should().Be(UserOutcome.NotFound);
    }

    [Fact]
    public async Task UpdateAsync_WhenEmailBelongsToAnotherUser_ReturnsEmailTaken()
    {
        await using var db = TestDatabase.Create();
        var user = UserServiceTestHelper.CreateUser(email: "first@secon.se");
        var other = UserServiceTestHelper.CreateUser(email: "second@secon.se");
        db.AppUsers.AddRange(user, other);
        await db.SaveChangesAsync();

        var sut = new UserService(db, _authService);

        var outcome = await sut.UpdateAsync(user.Id, new UpdateUserRequest
        {
            FirstName = "First",
            LastName = "User",
            Email = "SECOND@SECON.SE"
        });

        outcome.Should().Be(UserOutcome.EmailTaken);
        (await db.AppUsers.FindAsync(user.Id))!.Email.Should().Be("first@secon.se");
    }

    [Fact]
    public async Task UpdateAsync_KeepingOwnNormalizedEmail_UpdatesFieldsAndReturnsOk()
    {
        await using var db = TestDatabase.Create();
        var user = UserServiceTestHelper.CreateUser(firstName: "Gammal", lastName: "Namn", email: "anna@secon.se");
        db.AppUsers.Add(user);
        await db.SaveChangesAsync();

        var sut = new UserService(db, _authService);

        var outcome = await sut.UpdateAsync(user.Id, new UpdateUserRequest
        {
            FirstName = "  Ny  ",
            LastName = "  Efternamn ",
            Email = " ANNA@SECON.SE "
        });

        outcome.Should().Be(UserOutcome.Ok);

        var saved = await db.AppUsers.FindAsync(user.Id);
        saved!.FirstName.Should().Be("Ny");
        saved.LastName.Should().Be("Efternamn");
        saved.Email.Should().Be("anna@secon.se");
    }

    [Fact]
    public async Task UpdateAsync_OnUniqueViolationDuringSave_ReturnsEmailTaken()
    {
        await using var db = UserServiceTestHelper.CreateThrowingDb();
        var user = UserServiceTestHelper.CreateUser(email: "anna@secon.se");
        db.AppUsers.Add(user);
        await db.SaveChangesAsync();

        db.SaveException = UserServiceTestHelper.CreatePostgresUpdateException(PostgresErrorCodes.UniqueViolation);
        var sut = new UserService(db, _authService);

        var outcome = await sut.UpdateAsync(user.Id, new UpdateUserRequest
        {
            FirstName = "Anna",
            LastName = "Testsson",
            Email = "new@secon.se"
        });

        outcome.Should().Be(UserOutcome.EmailTaken);
    }

    [Fact]
    public async Task UpdateAsync_OnOtherDbUpdateException_Rethrows()
    {
        await using var db = UserServiceTestHelper.CreateThrowingDb();
        var user = UserServiceTestHelper.CreateUser(email: "anna@secon.se");
        db.AppUsers.Add(user);
        await db.SaveChangesAsync();

        db.SaveException = new DbUpdateException("boom", new InvalidOperationException());
        var sut = new UserService(db, _authService);

        var act = () => sut.UpdateAsync(user.Id, new UpdateUserRequest
        {
            FirstName = "Anna",
            LastName = "Testsson",
            Email = "new@secon.se"
        });

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    /**********************DeleteAsync*******************/
    [Fact]
    public async Task DeleteAsync_WhenUserMissing_ReturnsNotFound()
    {
        await using var db = TestDatabase.Create();
        var sut = new UserService(db, _authService);

        var outcome = await sut.DeleteAsync(Guid.NewGuid());

        outcome.Should().Be(UserOutcome.NotFound);
    }

    [Fact]
    public async Task DeleteAsync_WhenLastActiveUserManager_ReturnsLastUserManagerAndKeepsUser()
    {
        await using var db = TestDatabase.Create();
        var adminRole = UserServiceTestHelper.CreateRoleWithPermission("Admin", nameof(Permission.ManageUsers));
        var admin = UserServiceTestHelper.CreateUser(email: "admin@secon.se", passwordHash: "hash1", roles: [adminRole]);
        db.AppUsers.Add(admin);
        await db.SaveChangesAsync();

        var sut = new UserService(db, _authService);

        var outcome = await sut.DeleteAsync(admin.Id);

        outcome.Should().Be(UserOutcome.LastUserManager);
        (await db.AppUsers.FindAsync(admin.Id)).Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteAsync_WhenAllowed_RemovesUserAndReturnsOk()
    {
        await using var db = TestDatabase.Create();
        var user = UserServiceTestHelper.CreateUser(email: "user@secon.se", passwordHash: "hash1");
        db.AppUsers.Add(user);
        await db.SaveChangesAsync();

        var sut = new UserService(db, _authService);

        var outcome = await sut.DeleteAsync(user.Id);

        outcome.Should().Be(UserOutcome.Ok);
        (await db.AppUsers.FindAsync(user.Id)).Should().BeNull();
    }

    [Theory]
    [InlineData(PostgresErrorCodes.RestrictViolation)]
    [InlineData(PostgresErrorCodes.ForeignKeyViolation)]
    public async Task DeleteAsync_WhenReferencedByOtherRows_ReturnsHasData(string sqlState)
    {
        await using var db = UserServiceTestHelper.CreateThrowingDb();
        var user = UserServiceTestHelper.CreateUser(email: "user@secon.se", passwordHash: "hash1");
        db.AppUsers.Add(user);
        await db.SaveChangesAsync();

        db.SaveException = UserServiceTestHelper.CreatePostgresUpdateException(sqlState);
        var sut = new UserService(db, _authService);

        var outcome = await sut.DeleteAsync(user.Id);

        outcome.Should().Be(UserOutcome.HasData);
    }

    [Fact]
    public async Task DeleteAsync_OnOtherDbUpdateException_Rethrows()
    {
        await using var db = UserServiceTestHelper.CreateThrowingDb();
        var user = UserServiceTestHelper.CreateUser(email: "user@secon.se", passwordHash: "hash1");
        db.AppUsers.Add(user);
        await db.SaveChangesAsync();

        db.SaveException = UserServiceTestHelper.CreatePostgresUpdateException(PostgresErrorCodes.SerializationFailure);
        var sut = new UserService(db, _authService);
        var act = () => sut.DeleteAsync(user.Id);
        await act.Should().ThrowAsync<DbUpdateException>();
    }
}