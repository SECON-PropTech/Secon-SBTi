using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;
using BCryptNet = BCrypt.Net.BCrypt;
using SeconSbtiBackend.Authorization;

namespace tests.ServicesTests;

public class AuthServiceTests
{
    private const string Password = "password111";

    private static DbContextOptions<ApplicationDbContext> NewOptions() => 
        new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

    private static ApplicationDbContext Db() => new ApplicationDbContext(NewOptions());
    private static AuthService CreateSut(ApplicationDbContext db) => new(db);

    /**************Seeding Users: With and without Roles**************/
    private static async Task SeedUserAsync(
        ApplicationDbContext db,
        string email = "anna@secon.se",
        string? password = Password
    )
    {
       db.AppUsers.Add(new AppUser
       {
           FirstName = "Anna",
            LastName = "Testsson",
            Email = email,
            PasswordHash = password == null ? null : BCryptNet.HashPassword(password)
        });

       await db.SaveChangesAsync();
    }

    private static async Task<AppUser> SeedActiveUserForSessionsAsync(ApplicationDbContext db)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            FirstName = "Anna",
            LastName = "Testsson",
            Email = $"{Guid.NewGuid()}@secon.se",
            PasswordHash = BCryptNet.HashPassword(Password)
        };

        db.AppUsers.Add(user);
        await db.SaveChangesAsync();

        return user;
    }

    private static async Task<Guid> SeedUserWithRolesAsync(
    ApplicationDbContext db,
    params (string RoleName, string[] Permissions)[] roles)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            FirstName = "Anna",
            LastName = "Testsson",
            Email = "anna@secon.se",
            PasswordHash = BCryptNet.HashPassword(Password)
        };

        foreach (var (roleName, permissions) in roles)
        {
            var role = new Role { Id = Guid.NewGuid(), Name = roleName };
            foreach (var permission in permissions)
                role.RolePermissions.Add(new RolePermission { Permission = permission });
            user.Roles.Add(role);
        }

        db.AppUsers.Add(user);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return user.Id;
    }

    private static LoginRequestDTO LoginRequest(
        string email = "anna@secon.se",
        string password = Password) => new()
    {
        Email = email,
        Password = password
    };

    /*****************ValidateCredentialsAsync*******************/
    [Fact]
    public async Task ValidateCredentialsAsyncc_CorrectCredentials_ReturnsUser()
    {
        await using var db = Db();
        await SeedUserAsync(db);
        var result = await CreateSut(db).ValidateCredentialsAsync("anna@secon.se", Password);
        result.Should().NotBeNull();
        result!.Email.Should().Be("anna@secon.se");
    }

    [Fact]
    public async Task ValidateCredentialsAsync_WrongPassword_ReturnsNull()
    {
        await using var db = Db();
        await SeedUserAsync(db);
        var result = await CreateSut(db).ValidateCredentialsAsync("anna@secon.se", "wrongpassword");
        result.Should().BeNull();
    }

    [Fact]
    public async Task ValidateCredentialsAsync_UnknownEmail_ReturnsNull()
    {
        await using var db = Db();
        var result = await CreateSut(db).ValidateCredentialsAsync("unknown@secon.se", Password);
        result.Should().BeNull();
    }

    [Fact]
    public async Task ValidateCredentialsAsync_UserWithoutPasswordHash_ReturnsNull()
    {
        await using var db = Db();
        await SeedUserAsync(db, password: null);
        var result = await CreateSut(db).ValidateCredentialsAsync("anna@secon.se", Password);
        result.Should().BeNull();
    }

    [Fact]
    public async Task LoginAsync_NotActivatedAccount_ReturnsNull()
    {
        await using var db = Db();
        await SeedUserAsync(db, password: null);
        var result = await CreateSut(db).LoginAsync(LoginRequest());
        result.Should().BeNull();
    }

    /******************LoginAsync*********************/
    [Fact]
    public async Task LoginAsync_ValidRequest_ReturnsUser()
    {
        await using var db = Db();
        await SeedUserAsync(db);
        var result = await CreateSut(db).LoginAsync(LoginRequest());
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task LoginAsync_InvalidPassword_ReturnsNull()
    {
        await using var db = Db();
        await SeedUserAsync(db);
        var result = await CreateSut(db).LoginAsync(LoginRequest(password: "wrongPassword"));
        result.Should().BeNull();
    }

    [Fact]
    public async Task IsSessionValidAsync_ActiveSession_ReturnsTrue()
    {
        await using var db = Db();
        var user = await SeedActiveUserForSessionsAsync(db);
        var sut = CreateSut(db);

        var session = await sut.CreateSessionAsync(user.Id, TimeSpan.FromHours(12));
        var isValid = await sut.IsSessionValidAsync(user.Id, session.Id, user.SessionVersion);
        isValid.Should().BeTrue();
    }

    [Fact]
    public async Task IsSessionValidAsync_ExpiredSession_ReturnsFalse()
    {
        await using var db = Db();
        var user = await SeedActiveUserForSessionsAsync(db);

        var session = new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
        };

        db.UserSessions.Add(session);
        await db.SaveChangesAsync();
        var isValid = await CreateSut(db).IsSessionValidAsync(user.Id, session.Id, user.SessionVersion);
        isValid.Should().BeFalse();
    }

    [Fact]
    public async Task EndSessionAsync_RemovesOnlyRequestedSession()
    {
        await using var db = Db();
        var user = await SeedActiveUserForSessionsAsync(db);
        var sut = CreateSut(db);

        var currentSession = await sut.CreateSessionAsync(user.Id, TimeSpan.FromHours(12));
        var otherSession = await sut.CreateSessionAsync(user.Id, TimeSpan.FromHours(12));
        await sut.EndSessionAsync(user.Id, currentSession.Id);

        (await sut.IsSessionValidAsync(user.Id, currentSession.Id, user.SessionVersion)).Should().BeFalse();
        (await sut.IsSessionValidAsync(user.Id, otherSession.Id, user.SessionVersion)).Should().BeTrue();
    }


    /*****************GetCurrentUserAsync*******************/
    [Fact]
    public async Task GetCurrentUserAsync_UnknownUser_ReturnsNull()
    {
        await using var db = Db();
        await SeedUserWithRolesAsync(db);
        var result = await CreateSut(db).GetCurrentUserAsync(Guid.NewGuid());
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetCurrentUserAsync_ReturnsNameAndEmail()
    {
        await using var db = Db();
        var userId = await SeedUserWithRolesAsync(db);
        var result = await CreateSut(db).GetCurrentUserAsync(userId);

        result.Should().NotBeNull();
        result!.Id.Should().Be(userId);
        result.Name.Should().Be("Anna Testsson");
        result.Email.Should().Be("anna@secon.se");
    }

    [Fact]
    public async Task GetCurrentUserAsync_UserWithoutRoles_ReturnsEmptyRolesAndPermissions()
    {
        await using var db = Db();
        var userId = await SeedUserWithRolesAsync(db);
        var result = await CreateSut(db).GetCurrentUserAsync(userId);
        result!.Roles.Should().BeEmpty();
        result.Permissions.Should().BeEmpty();
    }

    [Fact]
    public async Task GetCurrentUserAsync_RolesAreSortedByName()
    {
        await using var db = Db();
        var userId = await SeedUserWithRolesAsync(db,
            ("Arbetsledare", []),
            ("Admin", []),
            ("Arbetare", []));

        var result = await CreateSut(db).GetCurrentUserAsync(userId);
        result!.Roles.Should().Equal("Admin", "Arbetare", "Arbetsledare");
    }

    [Fact]
    public async Task GetCurrentUserAsync_CollectsPermissionsFromAllRoles()
    {
        await using var db = Db();
        var userId = await SeedUserWithRolesAsync(db,
            ("Importör", [nameof(Permission.ImportMobigo), nameof(Permission.ImportVismaGoods)]),
            ("Admin", [nameof(Permission.ManageRoles)]));

        var result = await CreateSut(db).GetCurrentUserAsync(userId);
        result!.Permissions.Should().BeEquivalentTo(
            [Permission.ImportMobigo, Permission.ImportVismaGoods, Permission.ManageRoles]);
    }

    [Fact]
    public async Task GetCurrentUserAsync_SamePermissionInSeveralRoles_IsReturnedOnce()
    {
        await using var db = Db();
        var userId = await SeedUserWithRolesAsync(db,
            ("Admin", [nameof(Permission.ManageRoles)]),
            ("Chef", [nameof(Permission.ManageRoles)]));

        var result = await CreateSut(db).GetCurrentUserAsync(userId);
        result!.Permissions.Should().ContainSingle().Which.Should().Be(Permission.ManageRoles);
    }

    [Fact]
    public async Task GetCurrentUserAsync_NumericNameOfDefinedValue_IsSkipped()
    {
        // "1" = Permission.ImportMobigo through TryParse.
        await using var db = Db();
        var userId = await SeedUserWithRolesAsync(db, ("Konstig roll", ["1"]));
        var result = await CreateSut(db).GetCurrentUserAsync(userId);
        result!.Permissions.Should().BeEmpty();
    }

    [Fact]
    public async Task GetCurrentUserAsync_PermissionNameWithWrongCasing_IsSkipped()
    {
        await using var db = Db();
        var userId = await SeedUserWithRolesAsync(db, ("Gammal roll", ["importmobigo"]));
        var result = await CreateSut(db).GetCurrentUserAsync(userId);
        result!.Permissions.Should().BeEmpty();
    }
}