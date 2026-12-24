using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;
using tests.ControllersTests;
using Xunit;

namespace tests.AuthorizationTests;

/// <summary>
/// Sends HTTP requests to GET /api/materials.
/// Checks that anonymous users get 401, missing permissions give 403,
/// and ReadSoldProductEndOfLife allows access.
/// </summary>
public class MaterialsAuthorizationTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.ReadSoldProductUsage, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.WriteSoldProductUsage, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.WriteSoldProductEndOfLife, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.ReadSoldProductEndOfLife, HttpStatusCode.OK)]
    public async Task GetAll_requires_Scope_312_read_permission(
        bool loggedIn,
        Permission? permission,
        HttpStatusCode expectedStatus)
    {
        await using var app = await StartApi(permission);
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/materials");

        if (loggedIn)
        {
            request.Headers.Add(
                HeaderAuthenticationHandler.UserHeader,
                UserId.ToString());
        }

        using var response = await client.SendAsync(request);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    private static async Task<WebApplication> StartApi(
        Permission? permission)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        var databaseName = Guid.NewGuid().ToString();

        builder.Services.AddDbContext<ApplicationDbContext>(
            options => options.UseInMemoryDatabase(databaseName));

        builder.Services.AddScoped<IPermissionService, PermissionService>();
        builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();

        builder.Services.AddControllers()
            .AddApplicationPart(typeof(MaterialsController).Assembly);

        builder.Services
            .AddAuthentication(HeaderAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(
                HeaderAuthenticationHandler.SchemeName,
                null);

        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        using (var scope = app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var role = new Role
            {
                Id = Guid.NewGuid(),
                Name = "Test role"
            };

            if (permission.HasValue)
            {
                role.RolePermissions.Add(new RolePermission
                {
                    Permission = permission.Value.ToString()
                });
            }

            dbContext.AppUsers.Add(new AppUser
            {
                Id = UserId,
                FirstName = "Test",
                LastName = "User",
                Email = "materials@example.test",
                CreatedAt = DateTime.UtcNow,
                Roles = [role]
            });

            await dbContext.SaveChangesAsync();
        }

        await app.StartAsync();

        return app;
    }
}