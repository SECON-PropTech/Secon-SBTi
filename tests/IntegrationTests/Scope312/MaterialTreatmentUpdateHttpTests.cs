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
/// HTTP tests for updating a material's end-of-life treatment.
/// Uses TestServer, real permission checks and an InMemory database.
/// </summary>
public class MaterialTreatmentUpdateHttpTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid MaterialId = Guid.NewGuid();
    private static readonly Guid OtherMaterialId = Guid.NewGuid();
    private static readonly Guid OriginalTreatmentId = Guid.NewGuid();
    private static readonly Guid NewTreatmentId = Guid.NewGuid();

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
        HttpStatusCode.NoContent)]
    public async Task Update_requires_ManageMaterials(
        bool loggedIn,
        Permission? permission,
        HttpStatusCode expectedStatus)
    {
        await using var api = await TestApi.Start(permission);

        using var response = await api.Send(
            "PUT",
            TreatmentPath(MaterialId),
            new { treatmentId = NewTreatmentId },
            loggedIn);

        Assert.Equal(expectedStatus, response.StatusCode);

        await AssertStoredTreatmentAsync(
            api,
            expectedStatus == HttpStatusCode.NoContent
                ? NewTreatmentId
                : OriginalTreatmentId);
    }

    [Fact]
    public async Task Update_returns_204_and_catalogue_shows_new_treatment()
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        using var response = await api.Send(
            "PUT",
            TreatmentPath(MaterialId),
            new { treatmentId = NewTreatmentId });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());

        using var listResponse = await api.Send(
            "GET",
            "/api/materials");

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        var materials = await listResponse.Content
            .ReadFromJsonAsync<MaterialResponse[]>();

        Assert.NotNull(materials);
        Assert.Equal(2, materials.Length);

        var updated = Assert.Single(
            materials,
            material => material.Id == MaterialId);

        Assert.Equal(
            new MaterialResponse(
                MaterialId,
                "Koppar",
                NewTreatmentId,
                "Energiåtervinning"),
            updated);

        await AssertStoredTreatmentAsync(api, NewTreatmentId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Repeated_updates_return_204_without_creating_rows(
        bool changeTreatment)
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        var treatmentId = changeTreatment
            ? NewTreatmentId
            : OriginalTreatmentId;

        using var firstResponse = await api.Send(
            "PUT",
            TreatmentPath(MaterialId),
            new { treatmentId });

        using var secondResponse = await api.Send(
            "PUT",
            TreatmentPath(MaterialId),
            new { treatmentId });

        Assert.Equal(
            HttpStatusCode.NoContent,
            firstResponse.StatusCode);

        Assert.Equal(
            HttpStatusCode.NoContent,
            secondResponse.StatusCode);

        await AssertStoredTreatmentAsync(api, treatmentId);
    }

    [Fact]
    public async Task Unknown_material_returns_404_without_changing_catalogue()
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        using var response = await api.Send(
            "PUT",
            TreatmentPath(Guid.NewGuid()),
            new { treatmentId = NewTreatmentId });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        await AssertStoredTreatmentAsync(api, OriginalTreatmentId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Missing_or_null_treatment_returns_400(
        bool omitField)
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        var body = new Dictionary<string, object?>();

        if (!omitField)
        {
            body["treatmentId"] = null;
        }

        await AssertInvalidTreatmentAsync(api, body);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Empty_or_unknown_treatment_returns_400(
        bool emptyId)
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        await AssertInvalidTreatmentAsync(
            api,
            new
            {
                treatmentId = emptyId
                    ? Guid.Empty
                    : Guid.NewGuid()
            },
            emptyId
                ? "Välj en giltig slutbehandling."
                : "Slutbehandlingen finns inte.");
    }

    [Fact]
    public async Task Malformed_treatment_id_returns_400_without_changes()
    {
        await using var api = await TestApi.Start(
            Permission.ManageMaterials);

        using var response = await api.Send(
            "PUT",
            TreatmentPath(MaterialId),
            new { treatmentId = "not-a-guid" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await AssertStoredTreatmentAsync(api, OriginalTreatmentId);
    }

    private static string TreatmentPath(Guid materialId)
    {
        return $"/api/materials/{materialId}/treatment";
    }

    private static async Task AssertInvalidTreatmentAsync(
        TestApi api,
        object body,
        string? expectedMessage = null)
    {
        using var response = await api.Send(
            "PUT",
            TreatmentPath(MaterialId),
            body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problem);
        Assert.Contains("treatmentId", problem.Errors.Keys);

        if (expectedMessage is not null)
        {
            Assert.Contains(
                expectedMessage,
                problem.Errors["treatmentId"]);
        }

        await AssertStoredTreatmentAsync(api, OriginalTreatmentId);
    }

    private static async Task AssertStoredTreatmentAsync(
        TestApi api,
        Guid expectedTreatmentId)
    {
        using var scope = api.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var material = await db.Materials
            .AsNoTracking()
            .SingleAsync(row => row.Id == MaterialId);

        Assert.Equal("Koppar", material.Name);
        Assert.Equal(expectedTreatmentId, material.EolTreatmentId);

        var otherMaterial = await db.Materials
            .AsNoTracking()
            .SingleAsync(row => row.Id == OtherMaterialId);

        Assert.Equal("Stål", otherMaterial.Name);
        Assert.Equal(
            OriginalTreatmentId,
            otherMaterial.EolTreatmentId);

        Assert.Equal(2, await db.Materials.CountAsync());
        Assert.Equal(2, await db.WasteTreatments.CountAsync());
        Assert.Empty(await db.SoldProductMaterials.ToListAsync());
        Assert.Empty(await db.SoldProducts.ToListAsync());
    }

    private sealed class TestApi(
        WebApplication app,
        HttpClient client) : IAsyncDisposable
    {
        public IServiceProvider Services => app.Services;

        public static async Task<TestApi> Start(
            Permission? permission)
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
                    Name = "Material treatment update test role"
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
                    Email = "material-treatment-update@example.test",
                    CreatedAt = DateTime.UtcNow,
                    Roles = [role]
                });

                db.WasteTreatments.AddRange(
                    new WasteTreatment
                    {
                        Id = OriginalTreatmentId,
                        Name = "Materialåtervinning"
                    },
                    new WasteTreatment
                    {
                        Id = NewTreatmentId,
                        Name = "Energiåtervinning"
                    });

                db.Materials.AddRange(
                    new Material
                    {
                        Id = MaterialId,
                        Name = "Koppar",
                        EolTreatmentId = OriginalTreatmentId
                    },
                    new Material
                    {
                        Id = OtherMaterialId,
                        Name = "Stål",
                        EolTreatmentId = OriginalTreatmentId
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