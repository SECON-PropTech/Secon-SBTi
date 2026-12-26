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
/// HTTP authorization tests for Scope 3.11 and endpoints shared with Scope 3.12.
/// Product group lists accept either scope's read permission.
/// Product materials require ReadSoldProductEndOfLife to read and WriteSoldProductEndOfLife to update weights.
/// Anonymous requests return 401 and missing permissions return 403.
/// </summary>
public class Scope311AuthorizationTests
{
    private static readonly Guid UserId =
        Guid.Parse("20000000-0000-0000-0000-000000000311");

    private static readonly string AnyId = Guid.NewGuid().ToString();

    public static TheoryData<string, string> ReadEndpoints => new()
    {
        { "GET", "/api/scope311?year=2025" },
        { "GET", "/api/scope311/atmoz-export/products?year=2025" },
    };

    public static TheoryData<string, string> WriteEndpoints => new()
    {
        { "PUT", $"/api/products/{AnyId}" },
        { "DELETE", $"/api/material-lines/{AnyId}" },
    };

    // Product group administration requires a separate permission.
    public static TheoryData<string, string> ProductGroupWriteEndpoints => new()
    {
        { "POST", "/api/product-groups" },
        { "PUT", $"/api/product-groups/{AnyId}" },
        { "DELETE", $"/api/product-groups/{AnyId}" },
    };

    // Either scope's read permission allows access to these shared endpoints.
    public static TheoryData<string, string> SharedReadEndpoints => new()
    {
        { "GET", "/api/products" },
        { "GET", "/api/product-groups" },
        { "GET", $"/api/material-lines?productId={AnyId}&year=2025" },
    };

    public static TheoryData<string, string> SharedWriteEndpoints => new()
    {
        { "POST", "/api/products" },
        { "POST", "/api/material-lines" },
        { "PUT", $"/api/material-lines/{AnyId}" },
    };

    public static TheoryData<Permission, string, string>
        SharedEndpointsWithAllowedPermission => new()
    {
        { Permission.ReadSoldProductUsage, "GET", "/api/products" },
        { Permission.ReadSoldProductEndOfLife, "GET", "/api/products" },
        {
            Permission.ReadSoldProductUsage,
            "GET",
            $"/api/material-lines?productId={AnyId}&year=2025"
        },
        {
            Permission.ReadSoldProductEndOfLife,
            "GET",
            $"/api/material-lines?productId={AnyId}&year=2025"
        },
        { Permission.WriteSoldProductUsage, "POST", "/api/products" },
        { Permission.WriteSoldProductEndOfLife, "POST", "/api/products" },
        { Permission.WriteSoldProductUsage, "PUT", $"/api/material-lines/{AnyId}" },
        { Permission.WriteSoldProductEndOfLife, "PUT", $"/api/material-lines/{AnyId}" },
        { Permission.WriteSoldProductUsage, "POST", "/api/material-lines" },
        { Permission.WriteSoldProductEndOfLife, "POST", "/api/material-lines" },
    };

    [Theory]
    [MemberData(nameof(ReadEndpoints))]
    [MemberData(nameof(WriteEndpoints))]
    [MemberData(nameof(ProductGroupWriteEndpoints))]
    [MemberData(nameof(SharedReadEndpoints))]
    [MemberData(nameof(SharedWriteEndpoints))]
    public async Task Returns_401_when_not_logged_in(
        string method,
        string path)
    {
        await using var api = await TestApi.Start();

        using var response = await api.Send(
            method,
            path,
            loggedIn: false);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ReadEndpoints))]
    [MemberData(nameof(WriteEndpoints))]
    [MemberData(nameof(ProductGroupWriteEndpoints))]
    [MemberData(nameof(SharedReadEndpoints))]
    [MemberData(nameof(SharedWriteEndpoints))]
    public async Task Returns_403_without_permissions(
        string method,
        string path)
    {
        await using var api = await TestApi.Start();

        using var response = await api.Send(method, path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(WriteEndpoints))]
    [MemberData(nameof(ProductGroupWriteEndpoints))]
    [MemberData(nameof(SharedWriteEndpoints))]
    public async Task Read_permission_does_not_allow_writing(
        string method,
        string path)
    {
        await using var api = await TestApi.Start(
            Permission.ReadSoldProductUsage,
            Permission.ReadSoldProductEndOfLife);

        using var response = await api.Send(method, path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ReadEndpoints))]
    public async Task Read_permission_allows_reading(
        string method,
        string path)
    {
        await using var api = await TestApi.Start(
            Permission.ReadSoldProductUsage);

        using var response = await api.Send(method, path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ProductGroupWriteEndpoints))]
    public async Task Scope_311_write_permission_does_not_allow_managing_product_groups(
        string method,
        string path)
    {
        await using var api = await TestApi.Start(
            Permission.ReadSoldProductUsage,
            Permission.WriteSoldProductUsage);

        using var response = await api.Send(
            method,
            path,
            new { name = "Fläktar" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Manage_product_groups_permission_allows_creating_a_product_group()
    {
        await using var api = await TestApi.Start(
            Permission.ManageProductGroups);

        using var response = await api.Send(
            "POST",
            "/api/product-groups",
            new { name = "Fläktar" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Scope_312_permission_does_not_open_Scope_311_only_endpoints()
    {
        await using var api = await TestApi.Start(
            Permission.ReadSoldProductEndOfLife,
            Permission.WriteSoldProductEndOfLife);

        using var response = await api.Send(
            "GET",
            "/api/scope311?year=2025");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(Permission.ReadSoldProductUsage, HttpStatusCode.OK)]
    [InlineData(Permission.ReadSoldProductEndOfLife, HttpStatusCode.OK)]
    [InlineData(Permission.WriteSoldProductUsage, HttpStatusCode.Forbidden)]
    [InlineData(Permission.WriteSoldProductEndOfLife, HttpStatusCode.Forbidden)]
    [InlineData(Permission.ManageProductGroups, HttpStatusCode.Forbidden)]
    public async Task Product_group_list_requires_either_scopes_read_permission(
        Permission permission,
        HttpStatusCode expectedStatus)
    {
        await using var api = await TestApi.Start(permission);

        using var response = await api.Send(
            "GET",
            "/api/product-groups");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    // The request may still give 400 or 404 after authorization succeeds.
    [Theory]
    [MemberData(nameof(SharedEndpointsWithAllowedPermission))]
    public async Task Shared_endpoints_accept_Scope_311_or_312_permission(
        Permission permission,
        string method,
        string path)
    {
        await using var api = await TestApi.Start(permission);

        using var response = await api.Send(method, path);

        Assert.NotEqual(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        Assert.NotEqual(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Theory]
    [InlineData(
        "/api/product-materials",
        false,
        null,
        HttpStatusCode.Unauthorized)]
    [InlineData(
        "/api/product-materials",
        true,
        null,
        HttpStatusCode.Forbidden)]
    [InlineData(
        "/api/product-materials",
        true,
        Permission.ReadSoldProductUsage,
        HttpStatusCode.Forbidden)]
    [InlineData(
        "/api/product-materials",
        true,
        Permission.WriteSoldProductEndOfLife,
        HttpStatusCode.Forbidden)]
    [InlineData(
        "/api/product-materials",
        true,
        Permission.ReadSoldProductEndOfLife,
        HttpStatusCode.OK)]
    [InlineData(
        "/api/product-materials/00000000-0000-0000-0000-000000000312",
        false,
        null,
        HttpStatusCode.Unauthorized)]
    [InlineData(
        "/api/product-materials/00000000-0000-0000-0000-000000000312",
        true,
        null,
        HttpStatusCode.Forbidden)]
    [InlineData(
        "/api/product-materials/00000000-0000-0000-0000-000000000312",
        true,
        Permission.ReadSoldProductUsage,
        HttpStatusCode.Forbidden)]
    [InlineData(
        "/api/product-materials/00000000-0000-0000-0000-000000000312",
        true,
        Permission.WriteSoldProductEndOfLife,
        HttpStatusCode.Forbidden)]
    [InlineData(
        "/api/product-materials/00000000-0000-0000-0000-000000000312",
        true,
        Permission.ReadSoldProductEndOfLife,
        HttpStatusCode.NotFound)]
    public async Task Product_materials_require_Scope_312_read_permission(
        string path,
        bool loggedIn,
        Permission? permission,
        HttpStatusCode expectedStatus)
    {
        await using var api = permission.HasValue
            ? await TestApi.Start(permission.Value)
            : await TestApi.Start();

        using var response = await api.Send(
            "GET",
            path,
            loggedIn: loggedIn);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    // Unknown products return 404 after the write permission check succeeds.
    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.ReadSoldProductEndOfLife,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.WriteSoldProductUsage,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.WriteSoldProductEndOfLife,
        HttpStatusCode.NotFound)]
    public async Task Updating_material_weight_requires_Scope_312_write_permission(
        bool loggedIn,
        Permission? permission,
        HttpStatusCode expectedStatus)
    {
        await using var api = permission.HasValue
            ? await TestApi.Start(permission.Value)
            : await TestApi.Start();

        using var response = await api.Send(
            "PUT",
            $"/api/product-materials/{AnyId}/{AnyId}",
            new { weightKg = 1m },
            loggedIn: loggedIn);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    // The year check runs in the HTTP pipeline.
    [Theory]
    [InlineData("/api/scope311")]
    [InlineData("/api/scope311?year=1999")]
    [InlineData("/api/scope311?year=2101")]
    [InlineData("/api/scope311/atmoz-export/products")]
    [InlineData("/api/scope311/atmoz-export/products?year=1999")]
    public async Task Report_without_a_year_between_2000_and_2100_gives_400(
        string path)
    {
        await using var api = await TestApi.Start(
            Permission.ReadSoldProductUsage);

        using var response = await api.Send("GET", path);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Either scope's write permission allows registering a manual material line.
    /// No read permission is needed to create it.
    /// </summary>
    [Theory]
    [InlineData(Permission.WriteSoldProductUsage)]
    [InlineData(Permission.WriteSoldProductEndOfLife)]
    public async Task Write_permission_allows_creating_a_manual_material_line(
        Permission permission)
    {
        await using var api = await TestApi.Start(permission);

        using var productResponse = await api.Send(
            "POST",
            "/api/products",
            new { name = "Testprodukt för manuell registrering" });

        Assert.Equal(
            HttpStatusCode.Created,
            productResponse.StatusCode);

        var product = await productResponse.Content
            .ReadFromJsonAsync<Dictionary<string, Guid>>();

        Assert.NotNull(product);

        using var response = await api.Send(
            "POST",
            "/api/material-lines",
            new
            {
                productId = product["id"],
                quantity = 5,
                date = "2026-12-09",
                measurementQuality = "estimated",
                comment = "Manuell registrering"
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private sealed class TestApi(
        WebApplication app,
        HttpClient client) : IAsyncDisposable
    {
        public static async Task<TestApi> Start(
            params Permission[] permissions)
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            builder.Logging.ClearProviders();

            var databaseName = Guid.NewGuid().ToString();

            builder.Services.AddDbContext<ApplicationDbContext>(
                options => options.UseInMemoryDatabase(databaseName));

            builder.Services.AddScoped<
                IPermissionService,
                PermissionService>();

            builder.Services.AddScoped<
                IAuthorizationHandler,
                PermissionHandler>();

            builder.Services.AddScoped<ProductMaterialQueryService>();

            builder.Services.AddControllers()
                .AddApplicationPart(
                    typeof(ProductGroupsController).Assembly);

            builder.Services
                .AddAuthentication(
                    HeaderAuthenticationHandler.SchemeName)
                .AddScheme<
                    AuthenticationSchemeOptions,
                    HeaderAuthenticationHandler>(
                    HeaderAuthenticationHandler.SchemeName,
                    null);

            builder.Services.AddAuthorization();

            var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();

            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var role = new Role
                {
                    Id = Guid.NewGuid(),
                    Name = "Test role"
                };

                foreach (var permission in permissions)
                {
                    role.RolePermissions.Add(new RolePermission
                    {
                        Permission = permission.ToString()
                    });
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

        public async Task<HttpResponseMessage> Send(
            string method,
            string path,
            object? body = null,
            bool loggedIn = true)
        {
            using var request = new HttpRequestMessage(
                new HttpMethod(method),
                path);

            if (loggedIn)
            {
                request.Headers.Add(
                    HeaderAuthenticationHandler.UserHeader,
                    UserId.ToString());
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