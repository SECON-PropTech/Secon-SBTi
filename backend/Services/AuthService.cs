using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Models;
using BCryptNet = BCrypt.Net.BCrypt;

namespace SeconSbtiBackend.Services;

public class AuthService(ApplicationDbContext db) : IAuthService
{
    public async Task<AppUser?> ValidateCredentialsAsync(string email, string password)
    {
        var normalized = NormalizeEmail(email);

        var user = await db.AppUsers
            .FirstOrDefaultAsync(u => u.Email == normalized);

        if (user?.PasswordHash is null)
            return null;

        return BCryptNet.Verify(password, user.PasswordHash) ? user : null;
    }

    public async Task<AppUser?> LoginAsync(LoginRequestDTO request)
    {
        return await ValidateCredentialsAsync(request.Email, request.Password);
    }

    public async Task<CurrentUserDTO?> GetCurrentUserAsync(Guid userId)
    {
        var user = await db.AppUsers
            .Include(u => u.Roles)
                .ThenInclude(r => r.RolePermissions)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null)
            return null;

        var permissions = new List<Permission>();

        foreach (var rolePermission in user.Roles.SelectMany(r => r.RolePermissions))
        {
            // Skips names that aren't in the Permission enum
            if (Enum.TryParse(rolePermission.Permission, out Permission permission)
                && permission.ToString() == rolePermission.Permission
                && !permissions.Contains(permission))
            {
                permissions.Add(permission);
            }
        }

        return new CurrentUserDTO
        {
            Id = user.Id,
            Name = $"{user.FirstName} {user.LastName}",
            Email = user.Email,
            Roles = user.Roles.Select(r => r.Name).Order().ToList(),
            Permissions = permissions
        };
    }

    /// <summary>
    /// True if the user exists and has a password. Without a password the user is not activated and can't log in.
    /// </summary>
    public Task<bool> IsActivatedAsync(Guid userId) =>
        db.AppUsers.AnyAsync(u => u.Id == userId && u.PasswordHash != null);

    /// <summary>
    /// The form emails are stored in, so the same address always matches at login.
    /// </summary>
    public string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public string HashPassword(string password) => BCryptNet.HashPassword(password);
}