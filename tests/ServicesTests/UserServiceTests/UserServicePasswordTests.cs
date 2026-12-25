using FluentAssertions;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Services;  
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Authorization;
using NSubstitute; 
    
namespace tests.ServicesTests.UserServiceTests;

public class UserServicePasswordTests
{

    private readonly IAuthService _authService = Substitute.For<IAuthService>();

    public UserServicePasswordTests()
    {
        _authService.NormalizeEmail(Arg.Any<string>())
            .Returns(call => call.Arg<string>().Trim().ToLowerInvariant());

        _authService.HashPassword(Arg.Any<string>())
            .Returns(call => $"hashed:{call.Arg<string>()}");
    }
   
    /**********************SetPasswordAsync*******************/
    [Fact]
    public async Task SetPasswordAsync_WhenUserMissing_ReturnsNotFound()
    {
        await using var db = TestDatabase.Create();
        var sut = new UserService(db, _authService);

        var outcome = await sut.SetPasswordAsync(Guid.NewGuid(), new SetPasswordRequest
        {
            Password = "Password123!"
        });

        outcome.Should().Be(UserOutcome.NotFound);
    }

    [Fact]
    public async Task SetPasswordAsync_WhenUserExists_HashesAndSavesPassword()
    {
        await using var db = TestDatabase.Create();
        var user = UserServiceTestHelper.CreateUser(passwordHash: null);
        db.AppUsers.Add(user);
        await db.SaveChangesAsync();

        var sut = new UserService(db, _authService);

        var outcome = await sut.SetPasswordAsync(user.Id, new SetPasswordRequest
        {
            Password = "NewPassword1!"
        });

        outcome.Should().Be(UserOutcome.Ok);
        (await db.AppUsers.FindAsync(user.Id))!.PasswordHash.Should().Be("hashed:NewPassword1!");
    }

    /**********************RemovePasswordAsync*******************/
    [Fact]
    public async Task RemovePasswordAsync_WhenUserMissing_ReturnsNotFound()
    {
        await using var db = TestDatabase.Create();
        var sut = new UserService(db, _authService);

        var outcome = await sut.RemovePasswordAsync(Guid.NewGuid());

        outcome.Should().Be(UserOutcome.NotFound);
    }

    [Fact]
    public async Task RemovePasswordAsync_WhenOnlyActiveUserManager_ReturnsLastUserManager()
    {
        await using var db = TestDatabase.Create();
        var adminRole = UserServiceTestHelper.CreateRoleWithPermission("Admin", nameof(Permission.ManageUsers));
        var activeAdmin = UserServiceTestHelper.CreateUser(email: "admin1@secon.se", passwordHash: "hash1", roles: [adminRole]);
        var inactiveAdmin = UserServiceTestHelper.CreateUser(email: "admin2@secon.se", passwordHash: null, roles: [adminRole]);
        db.AppUsers.AddRange(activeAdmin, inactiveAdmin);
        await db.SaveChangesAsync();

        var sut = new UserService(db, _authService);

        var outcome = await sut.RemovePasswordAsync(activeAdmin.Id);

        outcome.Should().Be(UserOutcome.LastUserManager);
        (await db.AppUsers.FindAsync(activeAdmin.Id))!.PasswordHash.Should().Be("hash1");
    }

    [Fact]
    public async Task RemovePasswordAsync_WhenAnotherActiveUserManagerExists_ClearsPasswordAndReturnsOk()
    {
        await using var db = TestDatabase.Create();
        var adminRole = UserServiceTestHelper.CreateRoleWithPermission("Admin", nameof(Permission.ManageUsers));
        var admin1 = UserServiceTestHelper.CreateUser(email: "admin1@secon.se", passwordHash: "hash1", roles: [adminRole]);
        var admin2 = UserServiceTestHelper.CreateUser(email: "admin2@secon.se", passwordHash: "hash2", roles: [adminRole]);
        db.AppUsers.AddRange(admin1, admin2);
        await db.SaveChangesAsync();

        var sut = new UserService(db, _authService);

        var outcome = await sut.RemovePasswordAsync(admin1.Id);

        outcome.Should().Be(UserOutcome.Ok);
        (await db.AppUsers.FindAsync(admin1.Id))!.PasswordHash.Should().BeNull();
    }

    [Fact]
    public async Task RemovePasswordAsync_WhenUserHasOtherPermission_ClearsPasswordAndReturnsOk()
    {
        await using var db = TestDatabase.Create();
        var readerRole = UserServiceTestHelper.CreateRoleWithPermission("Reader", nameof(Permission.ReadPurchasedGoodsAndServices));
        var reader = UserServiceTestHelper.CreateUser(email: "reader@secon.se", passwordHash: "hash1", roles: [readerRole]);
        db.AppUsers.Add(reader);
        await db.SaveChangesAsync();

        var sut = new UserService(db, _authService);

        var outcome = await sut.RemovePasswordAsync(reader.Id);

        outcome.Should().Be(UserOutcome.Ok);
        (await db.AppUsers.FindAsync(reader.Id))!.PasswordHash.Should().BeNull();
    }

    [Fact]
    public async Task RemovePasswordAsync_WhenUserIsInactiveAndAnotherAdminIsActive_ReturnsOk()
    {
        await using var db = TestDatabase.Create();
        var adminRole = UserServiceTestHelper.CreateRoleWithPermission("Admin", nameof(Permission.ManageUsers));
        var activeAdmin = UserServiceTestHelper.CreateUser(email: "admin1@secon.se", passwordHash: "hash1", roles: [adminRole]);
        var inactiveAdmin = UserServiceTestHelper.CreateUser(email: "admin2@secon.se", passwordHash: null, roles: [adminRole]);
        db.AppUsers.AddRange(activeAdmin, inactiveAdmin);
        await db.SaveChangesAsync();

        var sut = new UserService(db, _authService);

        var outcome = await sut.RemovePasswordAsync(inactiveAdmin.Id);

        outcome.Should().Be(UserOutcome.Ok);
    }
}