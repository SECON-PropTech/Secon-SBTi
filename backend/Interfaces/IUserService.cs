using SeconSbtiBackend.DTOs;

namespace SeconSbtiBackend.Interfaces;

public enum UserOutcome
{
    Ok,
    NotFound,
    EmailTaken,
    HasData,
    LastUserManager,
    LastRoleManager
}

public interface IUserService
{
    /// <summary>
    /// Null if another user already has the email.
    /// </summary>
    Task<UserDTO?> CreateAsync(CreateUserRequest request);

    Task<UserOutcome> UpdateAsync(Guid id, UpdateUserRequest request);

    Task<UserOutcome> SetPasswordAsync(Guid id, SetPasswordRequest request);

    Task<UserOutcome> RemovePasswordAsync(Guid id);

    Task<UserOutcome> DeleteAsync(Guid id);
}
