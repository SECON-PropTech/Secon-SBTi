using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using NSubstitute;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Interfaces;

namespace tests.AuthorizationTests;

public class AnyPermissionAuthorizationTests
{
    private readonly IPermissionService _permissionService = Substitute.For<IPermissionService>();

    [Fact]
    public void Attribute_StoresPermissionsAndReturnsSelfAsRequirement()
    {
        var attribute = new HasAnyPermissionAttribute(Permission.ReadScope31, Permission.WriteScope31);
        attribute.Permissions.Should().Equal(Permission.ReadScope31, Permission.WriteScope31);
        attribute.GetRequirements().Should().ContainSingle().Which.Should().BeSameAs(attribute);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public async Task HandleAsync_WithoutValidGuidUserId_DoesNotSucceedOrQueryService(string? claimValue)
    {
        var claims = claimValue is null ? [] : new[] { new Claim(ClaimTypes.NameIdentifier, claimValue) };
        var requirement = new HasAnyPermissionAttribute(Permission.ManageUsers);
        var context = CreateContext(requirement, claims);

        await CreateHandler().HandleAsync(context);
        context.HasSucceeded.Should().BeFalse();
        await _permissionService.DidNotReceiveWithAnyArgs().HasPermissionAsync(default, default);
    }

    [Fact]
    public async Task HandleAsync_WhenFirstPermissionMatches_SucceedsAndShortCircuits()
    {
        var userId = Guid.NewGuid();
        _permissionService.HasPermissionAsync(userId, Permission.ReadScope31).Returns(true);

        var requirement = new HasAnyPermissionAttribute(Permission.ReadScope31, Permission.WriteScope31);
        var context = CreateContext(requirement, UserIdClaim(userId));

        await CreateHandler().HandleAsync(context);
        context.HasSucceeded.Should().BeTrue();
        await _permissionService.Received(1).HasPermissionAsync(userId, Permission.ReadScope31);
        await _permissionService.DidNotReceive().HasPermissionAsync(userId, Permission.WriteScope31);
    }

    [Fact]
    public async Task HandleAsync_WhenLaterPermissionMatches_Succeeds()
    {
        var userId = Guid.NewGuid();
        _permissionService.HasPermissionAsync(userId, Permission.ReadScope31).Returns(false);
        _permissionService.HasPermissionAsync(userId, Permission.WriteScope31).Returns(true);

        var requirement = new HasAnyPermissionAttribute(Permission.ReadScope31, Permission.WriteScope31);
        var context = CreateContext(requirement, UserIdClaim(userId));

        await CreateHandler().HandleAsync(context);
        context.HasSucceeded.Should().BeTrue();
        await _permissionService.Received(1).HasPermissionAsync(userId, Permission.ReadScope31);
        await _permissionService.Received(1).HasPermissionAsync(userId, Permission.WriteScope31);
    }

    [Fact]
    public async Task HandleAsync_WhenNoPermissionMatches_DoesNotSucceed()
    {
        var userId = Guid.NewGuid();
        _permissionService.HasPermissionAsync(userId, Arg.Any<Permission>()).Returns(false);

        var requirement = new HasAnyPermissionAttribute(Permission.ReadScope31, Permission.ManageRoles);
        var context = CreateContext(requirement, UserIdClaim(userId));

        await CreateHandler().HandleAsync(context);
        context.HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task HandleAsync_WithNoPermissionsConfigured_DoesNotSucceedOrQueryService()
    {
        var userId = Guid.NewGuid();
        var requirement = new HasAnyPermissionAttribute();
        var context = CreateContext(requirement, UserIdClaim(userId));

        await CreateHandler().HandleAsync(context);
        context.HasSucceeded.Should().BeFalse();
        await _permissionService.DidNotReceiveWithAnyArgs().HasPermissionAsync(default, default);
    }


    /************************Helpers***************************/
    private IAuthorizationHandler CreateHandler() => new AnyPermissionHandler(_permissionService);

    private static Claim[] UserIdClaim(Guid userId) =>
        [new(ClaimTypes.NameIdentifier, userId.ToString())];

    private static AuthorizationHandlerContext CreateContext(
        HasAnyPermissionAttribute requirement,
        IEnumerable<Claim> claims)
    {
        var identity = new ClaimsIdentity(claims, authenticationType: "Test");
        return new AuthorizationHandlerContext([requirement], new ClaimsPrincipal(identity), resource: null);
    }
}