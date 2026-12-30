using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;
using Microsoft.Extensions.Configuration;

namespace tests.ControllersTests;

public class AuthControllerTests
{
    private readonly IAuthService _authService = Substitute.For<IAuthService>();
    private readonly IAuthenticationService _auth = Substitute.For<IAuthenticationService>();
    private readonly IUserService _userService = Substitute.For<IUserService>();
        // A real limiter with the default limit (10). xUnit creates a new one for every test.
    private readonly LoginAccountLimiter _limiter = new(new ConfigurationBuilder().Build());
    private readonly AuthController _sut;

    public AuthControllerTests()
    {
        var services = new ServiceCollection();
        services.AddControllers();
        services.AddSingleton(_auth);
        services.AddSingleton(_userService);
        _sut = new AuthController(_authService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext{RequestServices = services.BuildServiceProvider()}
        
            }
        };
    }

    private static AppUser TestUser() => new(){
        Id = Guid.NewGuid(),
        FirstName = "Anna",
        LastName ="Testsson",
        Email = "anna@secon.se"
    };

    private void SetUser(params Claim[] claims){
        var identity = new ClaimsIdentity(claims, "test");
        _sut.ControllerContext.HttpContext.User = new ClaimsPrincipal(identity);
    }

    /**********************Register*******************/
    [Fact]
    public async Task Register_WithoutPassword_ReturnsValidationProblem()
    {
        var request = new CreateUserRequest
        {
            Password = null
        };

        var result = await _sut.Register(request, _userService);
        result.Result.Should().BeOfType<BadRequestObjectResult>();
        await _userService.DidNotReceive().CreateAsync(Arg.Any<CreateUserRequest>());
    }

    [Fact]
    public async Task Register_ExistingEmail_ReturnsConflict()
    {
        var request = new CreateUserRequest
        {
            Password = "Password123!"
        };

        _userService.CreateAsync(request).Returns((UserDTO?)null);
        var result = await _sut.Register(request, _userService);
        result.Result.Should().BeOfType<ConflictObjectResult>();
        await _userService.Received(1).CreateAsync(request);
    }

    [Fact]
    public async Task Register_ValidRequest_ReturnsCreated()
    {
        var user = new UserDTO
        {
            Id = Guid.NewGuid(),
            FirstName = "Anna",
            LastName = "Testsson",
            Email = "anna@secon.se"
        };

        var request = new CreateUserRequest
        {
            FirstName = "Anna",
            LastName = "Testsson",
            Email = "anna@secon.se",
            Password = "Password123!"
        };

        _userService.CreateAsync(request).Returns(user);

        var result = await _sut.Register(request, _userService);
        result.Result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status201Created);
        result.Result.Should().BeOfType<ObjectResult>().Which.Value.Should().BeEquivalentTo(user);
        await _userService.Received(1).CreateAsync(request);
    }

    /**********************Login**********************/
    [Fact]
    public async Task Login_ValidCredentials_CreatesSessionAndSignsInWithSessionClaim()
    {
        var user = TestUser();
        var session = new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddHours(12)
        };

        _authService.LoginAsync(Arg.Any<LoginRequestDTO>()).Returns(user);
        _authService
            .CreateSessionAsync(user.Id, Arg.Any<TimeSpan>())
            .Returns(Task.FromResult(session));

        var result = await _sut.Login(new LoginRequestDTO(), _limiter);

        result.Result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().BeOfType<UserDTO>()
            .Which.Id.Should().Be(user.Id);

        await _authService.Received(1)
            .CreateSessionAsync(user.Id, TimeSpan.FromHours(12));

        var expectedExpiresUtc = new DateTimeOffset(session.ExpiresAt);

        await _auth.Received(1).SignInAsync(
            Arg.Any<HttpContext>(),
            CookieAuthenticationDefaults.AuthenticationScheme,
            Arg.Is<ClaimsPrincipal>(principal =>
                principal.FindFirstValue(ClaimTypes.NameIdentifier) == user.Id.ToString() &&
                principal.FindFirstValue("session_id") == session.Id.ToString()),
            Arg.Is<AuthenticationProperties>(properties =>
                properties.ExpiresUtc.HasValue &&
                Math.Abs((properties.ExpiresUtc.Value - expectedExpiresUtc).TotalSeconds) < 1)
        );
    }

    [Fact]
    public async Task Login_InvalidCredentials_ReturnsUnauthorized()
    {
        _authService.LoginAsync(Arg.Any<LoginRequestDTO>()).Returns((AppUser?)null);
        var result = await _sut.Login(new LoginRequestDTO(), _limiter);
        result.Result.Should().BeOfType<UnauthorizedObjectResult>();
        await _auth.DidNotReceiveWithAnyArgs().SignInAsync(default!, default, default!, default);
    }

        [Fact]
    public async Task Login_TooManyAttempts_ReturnsTooManyRequests()
    {
        _authService.LoginAsync(Arg.Any<LoginRequestDTO>()).Returns((AppUser?)null);

        for (var attempt = 0; attempt < 10; attempt++)
        {
            await _sut.Login(new LoginRequestDTO(), _limiter);
        }

        var result = await _sut.Login(new LoginRequestDTO(), _limiter);
        result.Result.Should().BeOfType<ObjectResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status429TooManyRequests);

        // The blocked attempt must never reach the password check.
        await _authService.Received(10).LoginAsync(Arg.Any<LoginRequestDTO>());
    }

    /**********************Logout**********************/
    [Fact]
    public async Task Logout_SignsOutAndReturnsNoContent()
    {
        var result = await _sut.Logout();
        result.Should().BeOfType<NoContentResult>();
        await _auth.Received(1).SignOutAsync(
            Arg.Any<HttpContext>(), 
            CookieAuthenticationDefaults.AuthenticationScheme,
            Arg.Any<AuthenticationProperties>()
            );
    }

    [Fact]
    public async Task Logout_EndsClaimedSessionAndSignsOut()
    {
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();

        SetUser(
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim("session_id", sessionId.ToString())
        );

        var result = await _sut.Logout();

        result.Should().BeOfType<NoContentResult>();

        await _authService.Received(1).EndSessionAsync(userId, sessionId);

        await _auth.Received(1).SignOutAsync(
            Arg.Any<HttpContext>(),
            CookieAuthenticationDefaults.AuthenticationScheme,
            Arg.Any<AuthenticationProperties>()
        );
    }

    /**********************Me**********************/
    [Fact]
    public async Task Me_ReturnsCurrentUserClaims()
    {
        var userId = Guid.NewGuid();
        SetUser(
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, "Anna Testsson"),
            new Claim(ClaimTypes.Email, "anna@secon.se"),
            new Claim(ClaimTypes.Role, "Admin")
        );

        var expected = new CurrentUserDTO
        {
            Id = userId,
            Name = "Anna Testsson",
            Email = "anna@secon.se",
            Roles = new List<string> { "Admin" }
        };

        _authService.GetCurrentUserAsync(userId).Returns(expected);

        var result = await _sut.Me();
        result.Result.Should().BeOfType<OkObjectResult>()
        .Which.Value.Should().BeOfType<CurrentUserDTO>()
        .Which.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task Me_UserWithoutRoles_ReturnsEmptyRoles()
    {
        var userId = Guid.NewGuid();
        SetUser(
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, "Anna Testsson"),
            new Claim(ClaimTypes.Email, "anna@secon.se")
        );

        var expected = new CurrentUserDTO
        {
            Id = userId,
            Name = "Anna Testsson",
            Email = "anna@secon.se",
            Roles = new List<string>()
        };

        _authService.GetCurrentUserAsync(userId).Returns(expected);

        var result = await _sut.Me();
        result.Result.Should().BeOfType<OkObjectResult>()
        .Which.Value.Should().BeOfType<CurrentUserDTO>()
        .Which.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task Me_UserWithoutClaims_ReturnsUnauthorized()
    {
        SetUser();
        var result = await _sut.Me();
        result.Result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task Me_UserDoesNotExist_ReturnsUnauthorized()
    {
        var userId = Guid.NewGuid();
        SetUser(new Claim(ClaimTypes.NameIdentifier, userId.ToString()));

        _authService.GetCurrentUserAsync(userId).Returns((CurrentUserDTO?)null);
        var result = await _sut.Me();
        result.Result.Should().BeOfType<UnauthorizedResult>();
        await _authService.Received(1).GetCurrentUserAsync(userId);
    }
}