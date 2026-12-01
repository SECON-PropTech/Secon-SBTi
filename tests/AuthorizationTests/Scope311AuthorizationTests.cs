using System.Net;
using System.Net.Http.Json;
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
/// Sends real HTTP requests to the Scope 3.11 endpoints and checks who gets in:
/// not logged in gives 401, logged in without the right permission gives 403.
/// Endpoints that the Scope 3.12 page also uses only require login.
/// </summary>
public class Scope311AuthorizationTests
{
    private static readonly Guid UserId = Guid.Parse("20000000-0000-0000-0000-000000000311");
    private static readonly string AnyId = Guid.NewGuid().ToString();

    public static TheoryData<string, string> ReadEndpoints => new()
    {
        { "GET", "/api/product-groups" },
        { "GET", "/api/scope311?year=2025" },
    };

    public static TheoryData<string, string> WriteEndpoints => new()
    {
        { "POST", "/api/product-groups" },
        { "PUT", $"/api/product-groups/{AnyId}" },
        { "DELETE", $"/api/product-groups/{AnyId}" },
        { "PUT", $"/api/products/{AnyId}" },
        { "POST", "/api/material-lines" },
        { "DELETE", $"/api/material-lines/{AnyId}" },
    };

    public static TheoryData<string, string> SharedWithScope312Endpoints => new()
    {
        { "GET", "/api/products" },
        { "GET", $"/api/material-lines?productId={AnyId}&year=2025" },
        { "PUT", $"/api/material-lines/{AnyId}" },
    };

    [Theory]
    [MemberData(nameof(ReadEndpoints))]
    [MemberData(nameof(WriteEndpoints))]
    [MemberData(nameof(SharedWithScope312Endpoints))]
    public async Task Returns_401_when_not_logged_in(string method, string path)
    {
        await using var api = await TestApi.Start();

        using var response = await api.Send(method, path, loggedIn: false);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ReadEndpoints))]
    [MemberData(nameof(WriteEndpoints))]
    public async Task Returns_403_without_Scope_311_permissions(string method, string path)
    {
        await using var api = await TestApi.Start();

        using var response = await api.Send(method, path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(WriteEndpoints))]
    public async Task Read_permission_does_not_allow_writing(string method, string path)
    {
        await using var api = await TestApi.Start(Permission.ReadScope311);

        using var response = await api.Send(method, path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ReadEndpoints))]
    public async Task Read_permission_allows_reading(string method, string path)
    {
        await using var api = await TestApi.Start(Permission.ReadScope311);

        using var response = await api.Send(method, path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Write_permission_allows_creating_a_product_group()
    {
        await using var api = await TestApi.Start(Permission.WriteScope311);

        using var response = await api.Send("POST", "/api/product-groups", new { name = "Fläktar" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // The Scope 3.12 page uses these too, so a logged-in user without Scope 3.11 permissions must still get past authorization.
    [Theory]
    [MemberData(nameof(SharedWithScope312Endpoints))]
    public async Task Shared_endpoints_only_require_login(string method, string path)
    {
        await using var api = await TestApi.Start();

        using var response = await api.Send(method, path);

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private sealed class TestApi(WebApplication app, HttpClient client) : IAsyncDisposable
    {
        public static async Task<TestApi> Start(params Permission[] permissions)
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            builder.Logging.ClearProviders();
            var databaseName = Guid.NewGuid().ToString();
            builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
            builder.Services.AddScoped<IPermissionService, PermissionService>();
            builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
            builder.Services.AddControllers().AddApplicationPart(typeof(ProductGroupsController).Assembly);
            builder.Services.AddAuthentication(HeaderAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(HeaderAuthenticationHandler.SchemeName, null);
            builder.Services.AddAuthorization();

            var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();

            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var role = new Role { Id = Guid.NewGuid(), Name = "Test role" };

                foreach (var permission in permissions)
                {
                    role.RolePermissions.Add(new RolePermission { Permission = permission.ToString() });
                }

                dbContext.AppUsers.Add(new AppUser
                {
                    Id = UserId,
                    FirstName = "Test",
                    LastName = "User",
                    Email = "scope311@example.test",
                    CreatedAt = DateTime.UtcNow,
                    Roles = [role]
                });

                await dbContext.SaveChangesAsync();
            }

            return new TestApi(app, app.GetTestClient());
        }

        public async Task<HttpResponseMessage> Send(string method, string path, object? body = null, bool loggedIn = true)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);

            if (loggedIn)
            {
                request.Headers.Add(HeaderAuthenticationHandler.UserHeader, UserId.ToString());
            }

            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            return await client.SendAsync(request);
        }

        public async ValueTask DisposeAsync()
        {
            client.Dispose();
            await app.DisposeAsync();
        }
    }
}
