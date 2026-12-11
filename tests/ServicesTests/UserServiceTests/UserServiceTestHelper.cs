using SeconSbtiBackend.Data;
using SeconSbtiBackend.Models;
using Npgsql;
using Microsoft.EntityFrameworkCore;

namespace tests.ServicesTests.UserServiceTests;

public static class UserServiceTestHelper{
    public static AppUser CreateUser(
        string firstName = "Test",
        string lastName = "User",
        string email = "test@secon.se",
        string? passwordHash = "hash",
        IEnumerable<Role>? roles = null)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            PasswordHash = passwordHash
        };

        if (roles is not null)
        {
            foreach (var role in roles)
                user.Roles.Add(role);
        }

        return user;
    }

    public static Role CreateRoleWithPermission(string name, string permission)
    {
        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = name
        };

        role.RolePermissions.Add(new RolePermission
        {
            RoleId = role.Id,
            Permission = permission,
            Role = role
        });

        return role;
    }

    public static ThrowingDbContext CreateThrowingDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

        return new ThrowingDbContext(options);
    }

    public static DbUpdateException CreatePostgresUpdateException(string sqlState) =>
        new("Simulated database failure", new PostgresException("pg error", "ERROR", "ERROR", sqlState));

    public sealed class ThrowingDbContext(DbContextOptions<ApplicationDbContext> options)
        : ApplicationDbContext(options)
    {
        public Exception? SaveException { get; set; }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (SaveException is not null)
                return Task.FromException<int>(SaveException);

            return base.SaveChangesAsync(cancellationToken);
        }
    }
}