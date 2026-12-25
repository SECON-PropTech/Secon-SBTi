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
    // Verified when there is no user, so response time does not reveal which emails exist.
    private static readonly string DummyHash = BCryptNet.HashPassword("dummy-password");

    public async Task<AppUser?> ValidateCredentialsAsync(string email, string password)
    {
        var normalized = NormalizeEmail(email);
        var user = await db.AppUsers.FirstOrDefaultAsync(u => u.Email == normalized);
        var passwordMatches = BCryptNet.Verify(password, user?.PasswordHash ?? DummyHash);

        return user?.PasswordHash is not null && passwordMatches ? user : null;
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

    public async Task<UserSession> CreateSessionAsync(Guid userId, TimeSpan lifetime)
    {
         if (lifetime <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(lifetime));

        var session = new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ExpiresAt = DateTime.UtcNow.Add(lifetime)
        };

        db.UserSessions.Add(session);
        await db.SaveChangesAsync();

        return session;
    }

    public Task<bool> IsSessionValidAsync(Guid userId, Guid sessionId, int sessionVersion){
        var now = DateTime.UtcNow;

    return db.UserSessions.AnyAsync(session =>
        session.Id == sessionId &&
        session.UserId == userId &&
        session.ExpiresAt > now &&
        session.User.PasswordHash != null &&
        session.User.SessionVersion == sessionVersion);
    }
    public async Task EndSessionAsync(Guid userId, Guid sessionId)
    {
        var session = await db.UserSessions.SingleOrDefaultAsync(candidate =>
            candidate.Id == sessionId &&
            candidate.UserId == userId);

        if (session is null)
            return;

        db.UserSessions.Remove(session);
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// The form emails are stored in, so the same address always matches at login.
    /// </summary>
    public string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public string HashPassword(string password) => BCryptNet.HashPassword(password);
}