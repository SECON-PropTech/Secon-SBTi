using Microsoft.EntityFrameworkCore;
using Npgsql;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Models;

namespace SeconSbtiBackend.Services;

/// <summary>
/// Users are created and managed by admins. Email normalization and password hashing are done by the auth service.
/// A user without a password is not activated and can't log in.
/// At least one activated user must keep the ManageUsers permission, so admins can't lock everyone out.
/// </summary>
public class UserService(ApplicationDbContext dbContext, IAuthService authService) : IUserService
{
    private const string ManageUsersPermission = nameof(Permission.ManageUsers);
    private const string ManageRolesPermission = nameof(Permission.ManageRoles);

    public async Task<UserDTO?> CreateAsync(CreateUserRequest request)
    {
        var email = authService.NormalizeEmail(request.Email!);

        if (await IsEmailTakenAsync(email))
            return null;

        var user = new AppUser
        {
            FirstName = request.FirstName!.Trim(),
            LastName = request.LastName!.Trim(),
            Email = email,
            PasswordHash = request.Password is null ? null : authService.HashPassword(request.Password)
        };

        dbContext.AppUsers.Add(user);

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsPostgresError(exception, PostgresErrorCodes.UniqueViolation))
        {
            // Someone took the email between the check and the save.
            return null;
        }

        return new UserDTO
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email
        };
    }

    public async Task<UserOutcome> UpdateAsync(Guid id, UpdateUserRequest request)
    {
        var user = await dbContext.AppUsers.FindAsync(id);

        if (user is null)
            return UserOutcome.NotFound;

        var email = authService.NormalizeEmail(request.Email!);

        if (await IsEmailTakenAsync(email, exceptId: id))
            return UserOutcome.EmailTaken;

        user.FirstName = request.FirstName!.Trim();
        user.LastName = request.LastName!.Trim();
        user.Email = email;

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsPostgresError(exception, PostgresErrorCodes.UniqueViolation))
        {
            return UserOutcome.EmailTaken;
        }

        return UserOutcome.Ok;
    }

    public async Task<UserOutcome> SetPasswordAsync(Guid id, SetPasswordRequest request)
    {
        var user = await dbContext.AppUsers.FindAsync(id);

        if (user is null)
            return UserOutcome.NotFound;

        user.PasswordHash = authService.HashPassword(request.Password!);
        user.SessionVersion++;
        await dbContext.SaveChangesAsync();

        return UserOutcome.Ok;
    }

    public async Task<UserOutcome> RemovePasswordAsync(Guid id)
    {
        await using var transaction = await RoleManagerLock.AcquireAsync(dbContext);

        var user = await dbContext.AppUsers.FindAsync(id);

        if (user is null)
            return UserOutcome.NotFound;

        if (await IsLastActiveUserManagerAsync(id))
            return UserOutcome.LastUserManager;

        if (await IsLastActiveRoleManagerAsync(id))
            return UserOutcome.LastRoleManager;

        user.PasswordHash = null;
        user.SessionVersion++;
        await dbContext.SaveChangesAsync();

        if (transaction is not null)
            await transaction.CommitAsync();

        return UserOutcome.Ok;
    }

    public async Task<UserOutcome> DeleteAsync(Guid id)
    {
        await using var transaction = await RoleManagerLock.AcquireAsync(dbContext);

        var user = await dbContext.AppUsers.FindAsync(id);

        if (user is null)
            return UserOutcome.NotFound;

        // Checked before saving, so the last admin isn't told to remove their password instead (HasData).
        if (await IsLastActiveUserManagerAsync(id))
            return UserOutcome.LastUserManager;

        if (await IsLastActiveRoleManagerAsync(id))
            return UserOutcome.LastRoleManager;

        dbContext.AppUsers.Remove(user);

        try
        {
            await dbContext.SaveChangesAsync();
        }
        // Imports, purchases, audit log rows etc. point to the user and must not lose who made them.
        // ON DELETE RESTRICT gives RestrictViolation; ForeignKeyViolation covers foreign keys without it.
        catch (DbUpdateException exception) when (
            IsPostgresError(exception, PostgresErrorCodes.RestrictViolation) ||
            IsPostgresError(exception, PostgresErrorCodes.ForeignKeyViolation))
        {
            return UserOutcome.HasData;
        }

        if (transaction is not null)
            await transaction.CommitAsync();
            
        return UserOutcome.Ok;
    }

    /// <summary>
    /// True if the user is the only activated user (has a password) with the ManageUsers permission.
    /// </summary>
    private async Task<bool> IsLastActiveUserManagerAsync(Guid userId)
    {
        var activeManagerIds = await dbContext.AppUsers
            .Where(user => user.PasswordHash != null)
            .Where(user => user.Roles
                .SelectMany(role => role.RolePermissions)
                .Any(rolePermission => rolePermission.Permission == ManageUsersPermission))
            .Select(user => user.Id)
            .Take(2)
            .ToListAsync();

        return activeManagerIds is [var onlyId] && onlyId == userId;
    }

    /// <summary>
    /// True if the user is the only activated user with the ManageRoles permission.
    /// </summary>
    private async Task<bool> IsLastActiveRoleManagerAsync(Guid userId)
    {
        var activeManagerIds = await dbContext.AppUsers
            .Where(user => user.PasswordHash != null)
            .Where(user => user.Roles
                .SelectMany(role => role.RolePermissions)
                .Any(rolePermission => rolePermission.Permission == ManageRolesPermission))
            .Select(user => user.Id)
            .Take(2)
            .ToListAsync();

        return activeManagerIds is [var onlyId] && onlyId == userId;
    }

    private Task<bool> IsEmailTakenAsync(string email, Guid? exceptId = null) =>
        dbContext.AppUsers.AnyAsync(user => user.Email == email && user.Id != exceptId);

    private static bool IsPostgresError(DbUpdateException exception, string sqlState) =>
        exception.InnerException is PostgresException postgresException && postgresException.SqlState == sqlState;
}
