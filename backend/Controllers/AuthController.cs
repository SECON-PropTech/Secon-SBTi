using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Validation;
using Microsoft.AspNetCore.RateLimiting;
using SeconSbtiBackend.Services;
using SeconSbtiBackend.Models;

namespace SeconSbtiBackend.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>
    /// Lets developers create a user without logging in, e.g. the first one in a new database.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("register")]
    [DevelopmentOnly]
    [Tags("Dev only")]
    [EndpointDescription(
        "Only available in the Development environment.")]
    [ProducesResponseType(typeof(UserDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDTO>> Register(CreateUserRequest request, [FromServices] IUserService userService)
    {
        // Without a password the new user can't log in, and in a new database nobody else can set one.
        if (request.Password is null)
            return this.FieldValidationProblem("password", "Ange ett lösenord.");

        var user = await userService.CreateAsync(request);

        if (user is null)
            return Conflict(new { message = "Det finns redan en användare med den e-postadressen." });

        return StatusCode(StatusCodes.Status201Created, user);
    }

    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<UserDTO>> Login([FromBody] LoginRequestDTO request, [FromServices] LoginAccountLimiter accountLimiter)
    {
        // Normalized, so "Anna@secon.se" and "anna@secon.se" share the same limit.
        var email = authService.NormalizeEmail(request.Email);

        if (!accountLimiter.TryAcquire(email))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                message = "För många inloggningsförsök. Vänta några minuter och försök igen."
            });
        }
        
        var user = await authService.LoginAsync(request);
        if(user is null)
        {
            return Unauthorized(new
            {
                message = "Felaktig e-postadress eller lösenord."
            });
        }
        var session = await authService.CreateSessionAsync(user.Id, TimeSpan.FromHours(12));

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
            new Claim(ClaimTypes.Email, user.Email!),
            new Claim("session_version", user.SessionVersion.ToString()),
            new Claim("session_id", session.Id.ToString()),
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                ExpiresUtc = new DateTimeOffset(session.ExpiresAt)
            });
        return Ok(ToDto(user));

    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        if (Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) && 
            Guid.TryParse(User.FindFirstValue("session_id"), out var sessionId))
            {
            await authService.EndSessionAsync(userId, sessionId);
            }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserDTO>> Me()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var user = await authService.GetCurrentUserAsync(userId);

        if (user is null)
            return Unauthorized();

        return Ok(user);
    }

    private static UserDTO ToDto(AppUser u) => new()
    {
        Id = u.Id,
        FirstName = u.FirstName,
        LastName = u.LastName,
        Email = u.Email

    };
}