using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs.Scope312;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;
using tests.ControllersTests;
using Xunit;

namespace tests.IntegrationTests.Scope312;

/// <summary>
/// HTTP tests for creating waste treatments.
/// Uses TestServer, real permission checks and an isolated InMemory database.
/// </summary>
public class WasteTreatmentCreationHttpTests
{
    private const string Endpoint = "/api/waste-treatments";
    private static readonly Guid UserId = Guid.NewGuid();

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.ReadSoldProductEndOfLife,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.WriteSoldProductEndOfLife,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.ReadSoldProductUsage,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.WriteSoldProductUsage,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.ManageProductGroups,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.ManageRoles,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.ManageMaterials,
        HttpStatusCode.Created)]
    public async Task Create_requires_ManageMaterials(
        bool loggedIn,
        Permission? permission,
        HttpStatusCode expectedStatus)
    {
        await using var api = await TestApi.Start(permission);

        using var response = await api.Send(
            "POST",
            new { name = "Testbehandling" },
            loggedIn);

        Assert.Equal(expectedStatus, response.StatusCode);

        Assert.Equal(
            expectedStatus == HttpStatusCode.Created ? 1 : 0,
            await CountSavedAsync(api));
    }

    [Fact]
    public async Task Create_trims_name_and_returns_treatment_in_list()
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        using var response = await api.Send(
            "POST",
            new { name = "  Testbehandling  " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content
            .ReadFromJsonAsync<WasteTreatmentResponse>();

        Assert.NotNull(created);
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal("Testbehandling", created.Name);

        using var listResponse = await api.Send("GET");

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        var treatments = await listResponse.Content
            .ReadFromJsonAsync<WasteTreatmentResponse[]>();

        Assert.NotNull(treatments);
        Assert.Equal(created, Assert.Single(treatments));

        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var saved = Assert.Single(await db.WasteTreatments.ToListAsync());

        Assert.Equal(created.Id, saved.Id);
        Assert.Equal("Testbehandling", saved.Name);
        Assert.Empty(await db.Materials.ToListAsync());
        Assert.Empty(await db.SoldProductMaterials.ToListAsync());
    }

    [Fact]
    public async Task Missing_name_returns_400_without_saving()
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        await AssertInvalidAsync(
            api,
            new Dictionary<string, object?>(),
            "Ange slutbehandlingens namn.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public async Task Null_or_blank_name_returns_400_without_saving(
        string? name)
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        await AssertInvalidAsync(
            api,
            new { name },
            "Ange slutbehandlingens namn.");
    }

    [Theory]
    [InlineData(1, HttpStatusCode.Created)]
    [InlineData(100, HttpStatusCode.Created)]
    [InlineData(101, HttpStatusCode.BadRequest)]
    public async Task Name_length_is_validated(
        int length,
        HttpStatusCode expectedStatus)
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        using var response = await api.Send(
            "POST",
            new { name = new string('A', length) });

        Assert.Equal(expectedStatus, response.StatusCode);

        if (expectedStatus == HttpStatusCode.BadRequest)
        {
            await AssertNameErrorAsync(
                response,
                "Namnet får vara högst 100 tecken.");
        }
        else
        {
            var created = await response.Content
                .ReadFromJsonAsync<WasteTreatmentResponse>();

            Assert.NotNull(created);
            Assert.Equal(new string('A', length), created.Name);
        }

        Assert.Equal(
            expectedStatus == HttpStatusCode.Created ? 1 : 0,
            await CountSavedAsync(api));
    }

    [Theory]
    [InlineData("Testbehandling")]
    [InlineData("  Testbehandling  ")]
    public async Task Duplicate_name_returns_400_and_preserves_original(
        string duplicateName)
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        using var firstResponse = await api.Send(
            "POST",
            new { name = "Testbehandling" });

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        var created = await firstResponse.Content
            .ReadFromJsonAsync<WasteTreatmentResponse>();

        Assert.NotNull(created);

        using var duplicateResponse = await api.Send(
            "POST",
            new { name = duplicateName });

        await AssertNameErrorAsync(
            duplicateResponse,
            "Det finns redan en slutbehandling med det namnet.");

        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var saved = Assert.Single(await db.WasteTreatments.ToListAsync());

        Assert.Equal(created.Id, saved.Id);
        Assert.Equal("Testbehandling", saved.Name);
    }

    private static async Task AssertInvalidAsync(
        TestApi api,
        object body,
        string message)
    {
        using var response = await api.Send("POST", body);

        await AssertNameErrorAsync(response, message);

        Assert.Equal(0, await CountSavedAsync(api));
    }

    private static async Task AssertNameErrorAsync(
        HttpResponseMessage response,
        string message)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problem);
        Assert.Contains("name", problem.Errors.Keys);
        Assert.Equal(new[] { message }, problem.Errors["name"]);
    }

    private static async Task<int> CountSavedAsync(TestApi api)
    {
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        return await db.WasteTreatments.CountAsync();
    }

    private sealed class TestApi(
        WebApplication app,
        HttpClient client) : IAsyncDisposable
    {
        public IServiceProvider Services => app.Services;

        public static async Task<TestApi> Start(Permission? permission)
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

            builder.Services.AddControllers(options =>
                    options.ModelMetadataDetailsProviders.Add(
                        new SystemTextJsonValidationMetadataProvider()))
                .AddApplicationPart(
                    typeof(WasteTreatmentsController).Assembly);

            builder.Services
                .AddAuthentication(HeaderAuthenticationHandler.SchemeName)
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

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var role = new Role
                {
                    Id = Guid.NewGuid(),
                    Name = "Waste treatment test role"
                };

                if (permission.HasValue)
                {
                    role.RolePermissions.Add(new RolePermission
                    {
                        Permission = permission.Value.ToString()
                    });
                }

                db.AppUsers.Add(new AppUser
                {
                    Id = UserId,
                    FirstName = "Waste",
                    LastName = "Tester",
                    Email = "waste-treatment-creation@example.test",
                    CreatedAt = DateTime.UtcNow,
                    Roles = [role]
                });

                await db.SaveChangesAsync();
            }

            await app.StartAsync();

            return new TestApi(app, app.GetTestClient());
        }

        public async Task<HttpResponseMessage> Send(
            string method,
            object? body = null,
            bool loggedIn = true)
        {
            using var request = new HttpRequestMessage(
                new HttpMethod(method),
                Endpoint);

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