using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Models;

namespace SeconSbtiBackend.Interfaces;

public interface IAuthService
{
    Task<AppUser?> ValidateCredentialsAsync(string email, string password);
    Task<AppUser?> LoginAsync(LoginRequestDTO request);
    Task<CurrentUserDTO?> GetCurrentUserAsync(Guid userId);
    Task<bool> IsActivatedAsync(Guid userId);
    string NormalizeEmail(string email);
    string HashPassword(string password);
}
