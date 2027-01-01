using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using NSubstitute;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Interfaces;
using Xunit;

namespace tests.AuthorizationTests;

/// <summary>
/// Verifies the permission requirement on DELETE /api/material-lines/{id}.
/// Either scope's write permission is sufficient.
/// Read permissions and unrelated permissions do not allow deletion.
/// </summary>
public class MaterialLineDeletePermissionTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData(Permission.ReadSoldProductUsage, false)]
    [InlineData(Permission.ReadSoldProductEndOfLife, false)]
    [InlineData(Permission.WriteSoldProductUsage, true)]
    [InlineData(Permission.WriteSoldProductEndOfLife, true)]
    [InlineData(Permission.ManageProductGroups, false)]
    public async Task Delete_requires_either_scopes_write_permission(
        Permission? grantedPermission,
        bool expectedAllowed)
    {
        var method = typeof(MaterialLinesController)
            .GetMethod(nameof(MaterialLinesController.Delete));

        Assert.NotNull(method);

        var requirement = Assert.Single(
            method.GetCustomAttributes<HasPermissionAttribute>());

        var userId = Guid.NewGuid();

        var permissionService = Substitute.For<IPermissionService>();

        permissionService
            .HasPermissionAsync(userId, Arg.Any<Permission>())
            .Returns(call =>
                grantedPermission.HasValue &&
                call.ArgAt<Permission>(1) == grantedPermission.Value);

        var user = new ClaimsPrincipal(
            new ClaimsIdentity(
                [
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        userId.ToString())
                ],
                authenticationType: "Test"));

        var context = new AuthorizationHandlerContext(
            requirement.GetRequirements(),
            user,
            resource: null);

        var handler = new PermissionHandler(permissionService);

        await handler.HandleAsync(context);

        Assert.Equal(expectedAllowed, context.HasSucceeded);
    }
}