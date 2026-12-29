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
/// HTTP tests for material creation and the treatment dropdown.
/// Uses TestServer, real permission checks and an InMemory database.
/// </summary>
public class MaterialCreationHttpTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid TreatmentId = Guid.NewGuid();
    private static readonly Guid OtherTreatmentId = Guid.NewGuid();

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
        Permission.WriteSoldProductUsage,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.ManageProductGroups,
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
            "/api/materials",
            new { name = "Testmaterial", treatmentId = TreatmentId },
            loggedIn);

        Assert.Equal(expectedStatus, response.StatusCode);

        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        Assert.Equal(
            expectedStatus == HttpStatusCode.Created ? 1 : 0,
            await db.Materials.CountAsync());
    }

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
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
        Permission.WriteSoldProductEndOfLife,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.ManageProductGroups,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.ReadSoldProductEndOfLife,
        HttpStatusCode.OK)]
    [InlineData(
        true,
        Permission.ManageMaterials,
        HttpStatusCode.OK)]
    public async Task Treatment_list_requires_read_or_management_permission(
        bool loggedIn,
        Permission? permission,
        HttpStatusCode expectedStatus)
    {
        await using var api = await TestApi.Start(permission);

        using var response = await api.Send(
            "GET",
            "/api/waste-treatments",
            loggedIn: loggedIn);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task Create_trims_name_and_returns_material_in_catalogue()
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        using var response = await api.Send(
            "POST",
            "/api/materials",
            new { name = "  Koppar  ", treatmentId = TreatmentId });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content
            .ReadFromJsonAsync<MaterialResponse>();

        Assert.NotNull(created);
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal("Koppar", created.Name);
        Assert.Equal(TreatmentId, created.TreatmentId);
        Assert.Equal("Materialåtervinning", created.TreatmentName);

        using var listResponse = await api.Send("GET", "/api/materials");

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        var materials = await listResponse.Content
            .ReadFromJsonAsync<MaterialResponse[]>();

        Assert.NotNull(materials);
        Assert.Equal(created, Assert.Single(materials));

        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        Assert.Empty(await db.SoldProductMaterials.ToListAsync());
        Assert.Equal(2, await db.WasteTreatments.CountAsync());
    }

    [Theory]
    [InlineData("name")]
    [InlineData("treatmentId")]
    public async Task Missing_required_fields_return_400(
        string missingField)
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        var body = new Dictionary<string, object?>
        {
            ["name"] = "Koppar",
            ["treatmentId"] = TreatmentId
        };

        body.Remove(missingField);

        await AssertInvalidAsync(api, body, missingField);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Missing_or_blank_name_returns_400(string? name)
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        await AssertInvalidAsync(
            api,
            new { name, treatmentId = TreatmentId },
            "name");
    }

    [Theory]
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
            "/api/materials",
            new
            {
                name = new string('A', length),
                treatmentId = TreatmentId
            });

        Assert.Equal(expectedStatus, response.StatusCode);

        if (expectedStatus == HttpStatusCode.BadRequest)
        {
            var problem = await response.Content
                .ReadFromJsonAsync<ValidationProblemDetails>();

            Assert.NotNull(problem);
            Assert.Contains("name", problem.Errors.Keys);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Empty_or_unknown_treatment_returns_400(
        bool emptyId)
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        await AssertInvalidAsync(
            api,
            new
            {
                name = "Koppar",
                treatmentId = emptyId ? Guid.Empty : Guid.NewGuid()
            },
            "treatmentId");
    }

    [Fact]
    public async Task Duplicate_name_returns_400_without_changing_original()
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        using var firstResponse = await api.Send(
            "POST",
            "/api/materials",
            new { name = "Koppar", treatmentId = TreatmentId });

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        using var duplicateResponse = await api.Send(
            "POST",
            "/api/materials",
            new { name = " Koppar ", treatmentId = OtherTreatmentId });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            duplicateResponse.StatusCode);

        var problem = await duplicateResponse.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problem);
        Assert.Contains("name", problem.Errors.Keys);

        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var saved = Assert.Single(await db.Materials.ToListAsync());

        Assert.Equal("Koppar", saved.Name);
        Assert.Equal(TreatmentId, saved.EolTreatmentId);
    }

    [Fact]
    public async Task Treatment_list_returns_unused_treatments_sorted_by_name()
    {
        await using var api = await TestApi.Start(
            Permission.ReadSoldProductEndOfLife);

        using var response = await api.Send(
            "GET",
            "/api/waste-treatments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var treatments = await response.Content
            .ReadFromJsonAsync<WasteTreatmentResponse[]>();

        Assert.NotNull(treatments);
        Assert.Equal(
            new[]
            {
                new WasteTreatmentResponse(
                    OtherTreatmentId,
                    "Energiåtervinning"),
                new WasteTreatmentResponse(
                    TreatmentId,
                    "Materialåtervinning")
            },
            treatments);
    }

    private static async Task AssertInvalidAsync(
        TestApi api,
        object body,
        string field)
    {
        using var response = await api.Send(
            "POST",
            "/api/materials",
            body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problem);
        Assert.Contains(field, problem.Errors.Keys);

        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        Assert.Equal(0, await db.Materials.CountAsync());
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
                .AddApplicationPart(typeof(MaterialsController).Assembly);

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
                    Name = "Material test role"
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
                    FirstName = "Material",
                    LastName = "Tester",
                    Email = "material-creation@example.test",
                    CreatedAt = DateTime.UtcNow,
                    Roles = [role]
                });

                db.WasteTreatments.AddRange(
                    new WasteTreatment
                    {
                        Id = TreatmentId,
                        Name = "Materialåtervinning"
                    },
                    new WasteTreatment
                    {
                        Id = OtherTreatmentId,
                        Name = "Energiåtervinning"
                    });

                await db.SaveChangesAsync();
            }

            await app.StartAsync();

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