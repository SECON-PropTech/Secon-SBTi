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
using SeconSbtiBackend.DTOs.Scope312;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;
using tests.ControllersTests;
using Xunit;

namespace tests.IntegrationTests.Scope312;

/// <summary>
/// HTTP tests for annual Scope 3.12 export data.
/// Uses InMemory to verify calculations, period filtering and authorization.
/// </summary>
public class AtmozScope312ExportTests
{
    private const string Endpoint =
        "/api/scope312/atmoz-export/products";

    private static readonly Guid UserId = Guid.NewGuid();

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.ReadSoldProductUsage, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.WriteSoldProductUsage, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.WriteSoldProductEndOfLife, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.ReadSoldProductEndOfLife, HttpStatusCode.OK)]
    public async Task Export_requires_Scope_312_read_permission(
        bool loggedIn,
        Permission? permission,
        HttpStatusCode expectedStatus)
    {
        await using var app = await StartApi(permission);
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"{Endpoint}?year=2026");

        if (loggedIn)
        {
            request.Headers.Add(
                HeaderAuthenticationHandler.UserHeader,
                UserId.ToString());
        }

        using var response = await client.SendAsync(request);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?year=1999")]
    [InlineData("?year=2101")]
    public async Task Export_rejects_missing_or_invalid_year(string query)
    {
        await using var app = await StartApi(Permission.ReadSoldProductEndOfLife);
        using var client = CreateLoggedInClient(app);

        using var response = await client.GetAsync(Endpoint + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Export_returns_empty_result_without_registered_data()
    {
        await using var app = await StartApi(Permission.ReadSoldProductEndOfLife);
        using var client = CreateLoggedInClient(app);

        var result = await client.GetFromJsonAsync<AtmozScope312ExportResponse>(
            $"{Endpoint}?year=2026");

        Assert.NotNull(result);
        Assert.Equal(2026, result.Year);
        Assert.Empty(result.Rows);
        Assert.Empty(result.ProductsWithoutMaterials);
        Assert.Equal(0m, result.TotalWeightKg);
    }

    [Fact]
    public async Task Export_uses_year_quantities_and_preserves_material_precision()
    {
        await using var app = await StartApi(
            Permission.ReadSoldProductEndOfLife,
            seedReportData: true);

        using var client = CreateLoggedInClient(app);

        var result = await client.GetFromJsonAsync<AtmozScope312ExportResponse>(
            $"{Endpoint}?year=2026");

        Assert.NotNull(result);
        Assert.Equal(4, result.Rows.Count);

        // (2 + 3) products × (0.1234 + 2) kg per product.
        Assert.Equal(10.617m, result.TotalWeightKg);

        Assert.All(result.Rows, row =>
        {
            Assert.Equal("Secon", row.OrgLevel1);
            Assert.Equal("Pump", row.ProductType);
            Assert.Null(row.Country);
        });

        var measuredPlastic = Assert.Single(
     result.Rows,
     row => row.WasteType == "Plast" &&
            row.MeasuredOrEstimated == "Uppmätt");

        Assert.Equal(0.2468m, measuredPlastic.WeightKg);
        Assert.Equal("Första registreringen", measuredPlastic.Comment);
        Assert.Equal("Materialåtervinning", measuredPlastic.WasteTreatment);

        var estimatedPlastic = Assert.Single(
            result.Rows,
            row => row.WasteType == "Plast" &&
                   row.MeasuredOrEstimated == "Uppskattat");

        Assert.Equal(0.3702m, estimatedPlastic.WeightKg);
        Assert.Equal("Sista registreringen", estimatedPlastic.Comment);

        Assert.Equal(
            new[] { "Produkt utan material" },
            result.ProductsWithoutMaterials);

        Assert.DoesNotContain(
            "Produkt utan försäljning",
            result.ProductsWithoutMaterials);
    }

    private static HttpClient CreateLoggedInClient(WebApplication app)
    {
        var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add(
            HeaderAuthenticationHandler.UserHeader,
            UserId.ToString());

        return client;
    }

    private static async Task<WebApplication> StartApi(
        Permission? permission,
        bool seedReportData = false)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        var databaseName = Guid.NewGuid().ToString();

        builder.Services.AddDbContext<ApplicationDbContext>(
            options => options.UseInMemoryDatabase(databaseName));

        builder.Services.AddScoped<IPermissionService, PermissionService>();
        builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        builder.Services.AddScoped<ProductMaterialQueryService>();
        builder.Services.AddScoped<
            IAtmozScope312ExportService,
            AtmozScope312ExportService>();

        builder.Services.AddControllers()
            .AddApplicationPart(
                typeof(AtmozScope312ExportsController).Assembly);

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
            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var role = new Role
            {
                Id = Guid.NewGuid(),
                Name = "Export test role"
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
                FirstName = "Test",
                LastName = "User",
                Email = "scope312-export@example.test",
                CreatedAt = DateTime.UtcNow,
                Roles = [role]
            });

            if (seedReportData)
            {
                SeedReportData(db);
            }

            await db.SaveChangesAsync();
        }

        await app.StartAsync();

        return app;
    }

    private static void SeedReportData(ApplicationDbContext db)
    {
        var treatment = new WasteTreatment
        {
            Id = Guid.NewGuid(),
            Name = "Materialåtervinning"
        };

        var plastic = new Material
        {
            Id = Guid.NewGuid(),
            Name = "Plast",
            EolTreatmentId = treatment.Id,
            EolTreatment = treatment
        };

        var metal = new Material
        {
            Id = Guid.NewGuid(),
            Name = "Metall",
            EolTreatmentId = treatment.Id,
            EolTreatment = treatment
        };

        var product = new SoldProduct
        {
            Id = Guid.NewGuid(),
            Name = "Pump",
            MeasurementQuality = "estimated"
        };

        var missingMaterial = new SoldProduct
        {
            Id = Guid.NewGuid(),
            Name = "Produkt utan material",
            MeasurementQuality = "estimated"
        };

        db.SoldProducts.AddRange(
            product,
            missingMaterial,
            new SoldProduct
            {
                Id = Guid.NewGuid(),
                Name = "Produkt utan försäljning",
                MeasurementQuality = "estimated"
            });

        db.Materials.AddRange(plastic, metal);

        db.SoldProductMaterials.AddRange(
            new SoldProductMaterial
            {
                ProductId = product.Id,
                MaterialId = plastic.Id,
                WeightKg = 0.1234m
            },
            new SoldProductMaterial
            {
                ProductId = product.Id,
                MaterialId = metal.Id,
                WeightKg = 2m
            });

        AddEntry(
            db, product, 2m, new DateOnly(2026, 1, 1),
            "measured", "Första registreringen");

        AddEntry(
            db, product, 3m, new DateOnly(2026, 12, 31),
            "estimated", "Sista registreringen");

        AddEntry(
            db, product, 100m, new DateOnly(2025, 12, 31),
            "measured", "Ska inte exporteras");

        AddEntry(
            db, product, 100m, new DateOnly(2027, 1, 1),
            "measured", "Ska inte exporteras");

        AddEntry(
            db, missingMaterial, 4m, new DateOnly(2026, 3, 1),
            "estimated", null);
    }

    private static void AddEntry(
        ApplicationDbContext db,
        SoldProduct product,
        decimal quantity,
        DateOnly date,
        string quality,
        string? comment)
    {
        db.MobigoMaterialLines.Add(new MobigoMaterialLine
        {
            Id = Guid.NewGuid(),
            ProductId = product.Id,
            Quantity = quantity,
            Date = date,
            MeasurementQuality = quality,
            Comment = comment
        });
    }
}