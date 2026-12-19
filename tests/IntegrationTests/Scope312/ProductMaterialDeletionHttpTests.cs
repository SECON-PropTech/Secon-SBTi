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
/// HTTP tests for removing material connections from products.
/// Verifies permissions, missing connections and preservation of other data.
/// Uses TestServer and InMemory, without an external database.
/// </summary>
public class ProductMaterialDeletionHttpTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid OtherProductId = Guid.NewGuid();
    private static readonly Guid MaterialId = Guid.NewGuid();
    private static readonly Guid OtherMaterialId = Guid.NewGuid();

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.ReadScope311, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.WriteScope311, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.ReadScope312, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.WriteScope312, HttpStatusCode.NoContent)]
    public async Task Delete_requires_Scope_312_write_permission(
        bool loggedIn,
        Permission? permission,
        HttpStatusCode expectedStatus)
    {
        await using var api = permission.HasValue
            ? await TestApi.Start(permission.Value)
            : await TestApi.Start();

        using var response = await api.Send(
            "DELETE",
            $"/api/product-materials/{ProductId}/{MaterialId}",
            loggedIn);

        Assert.Equal(expectedStatus, response.StatusCode);

        using var scope = api.Services.CreateScope();
        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var connectionExists = await dbContext.SoldProductMaterials
            .AnyAsync(row =>
                row.ProductId == ProductId &&
                row.MaterialId == MaterialId);

        Assert.Equal(
            expectedStatus != HttpStatusCode.NoContent,
            connectionExists);

        Assert.Equal(2, await dbContext.Materials.CountAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_preserves_products_catalog_and_other_connections(
        bool removeLastMaterial)
    {
        await using var api = await TestApi.Start(
            Permission.ReadScope312,
            Permission.WriteScope312);

        using var response = await api.Send(
            "DELETE",
            $"/api/product-materials/{ProductId}/{MaterialId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        if (removeLastMaterial)
        {
            using var secondResponse = await api.Send(
                "DELETE",
                $"/api/product-materials/{ProductId}/{OtherMaterialId}");

            Assert.Equal(
                HttpStatusCode.NoContent,
                secondResponse.StatusCode);
        }

        using var getResponse = await api.Send(
            "GET",
            $"/api/product-materials/{ProductId}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var product = await getResponse.Content
            .ReadFromJsonAsync<ProductMaterialsResponse>();

        Assert.NotNull(product);
        Assert.Equal(ProductId, product.ProductId);

        if (removeLastMaterial)
        {
            Assert.Empty(product.Materials);
        }
        else
        {
            var remainingMaterial = Assert.Single(product.Materials);

            Assert.Equal(
                OtherMaterialId,
                remainingMaterial.MaterialId);

            Assert.Equal(0.30m, remainingMaterial.WeightKg);
        }

        using var scope = api.Services.CreateScope();
        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        Assert.False(await dbContext.SoldProductMaterials
            .AnyAsync(row =>
                row.ProductId == ProductId &&
                row.MaterialId == MaterialId));

        Assert.Equal(2, await dbContext.SoldProducts.CountAsync());
        Assert.Equal(2, await dbContext.Materials.CountAsync());
        Assert.Equal(1, await dbContext.WasteTreatments.CountAsync());

        Assert.Equal(
            removeLastMaterial ? 1 : 2,
            await dbContext.SoldProductMaterials.CountAsync());

        var otherProductMaterial = await dbContext.SoldProductMaterials
            .SingleAsync(row =>
                row.ProductId == OtherProductId &&
                row.MaterialId == MaterialId);

        Assert.Equal(0.50m, otherProductMaterial.WeightKg);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task Delete_returns_404_for_missing_product_material_or_connection(
        bool unknownProduct,
        bool unknownMaterial)
    {
        await using var api = await TestApi.Start(
            Permission.WriteScope312);

        // OtherProductId and OtherMaterialId both exist, but are not linked.
        var productId = unknownProduct
            ? Guid.NewGuid()
            : OtherProductId;

        var materialId = unknownMaterial
            ? Guid.NewGuid()
            : OtherMaterialId;

        using var response = await api.Send(
            "DELETE",
            $"/api/product-materials/{productId}/{materialId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = api.Services.CreateScope();
        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        Assert.Equal(3, await dbContext.SoldProductMaterials.CountAsync());
        Assert.Equal(2, await dbContext.Materials.CountAsync());
        Assert.Equal(2, await dbContext.SoldProducts.CountAsync());
    }

    [Fact]
    public async Task Delete_returns_404_when_repeated()
    {
        await using var api = await TestApi.Start(
            Permission.WriteScope312);

        var path = $"/api/product-materials/{ProductId}/{MaterialId}";

        using var firstResponse = await api.Send("DELETE", path);
        using var secondResponse = await api.Send("DELETE", path);

        Assert.Equal(
            HttpStatusCode.NoContent,
            firstResponse.StatusCode);

        Assert.Equal(
            HttpStatusCode.NotFound,
            secondResponse.StatusCode);

        using var scope = api.Services.CreateScope();
        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        Assert.Equal(2, await dbContext.SoldProductMaterials.CountAsync());
        Assert.Equal(2, await dbContext.Materials.CountAsync());
    }

    private sealed class TestApi(
        WebApplication app,
        HttpClient client) : IAsyncDisposable
    {
        public IServiceProvider Services => app.Services;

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
                    typeof(ProductMaterialsController).Assembly);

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

            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                await SeedAsync(dbContext, permissions);
            }

            await app.StartAsync();

            return new TestApi(app, app.GetTestClient());
        }

        private static async Task SeedAsync(
            ApplicationDbContext dbContext,
            Permission[] permissions)
        {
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

            var treatment = new WasteTreatment
            {
                Id = Guid.NewGuid(),
                Name = "Materialåtervinning"
            };

            dbContext.AddRange(
                treatment,
                new Material
                {
                    Id = MaterialId,
                    Name = "Plast",
                    EolTreatmentId = treatment.Id
                },
                new Material
                {
                    Id = OtherMaterialId,
                    Name = "Stål",
                    EolTreatmentId = treatment.Id
                },
                new SoldProduct
                {
                    Id = ProductId,
                    Name = "Produkt med två material",
                    MeasurementQuality = "estimated"
                },
                new SoldProduct
                {
                    Id = OtherProductId,
                    Name = "Annan produkt",
                    MeasurementQuality = "estimated"
                },
                new AppUser
                {
                    Id = UserId,
                    FirstName = "Test",
                    LastName = "User",
                    Email = "material-deletion@example.test",
                    CreatedAt = DateTime.UtcNow,
                    Roles = [role]
                });

            dbContext.SoldProductMaterials.AddRange(
                new SoldProductMaterial
                {
                    ProductId = ProductId,
                    MaterialId = MaterialId,
                    WeightKg = 0.12m
                },
                new SoldProductMaterial
                {
                    ProductId = ProductId,
                    MaterialId = OtherMaterialId,
                    WeightKg = 0.30m
                },
                new SoldProductMaterial
                {
                    ProductId = OtherProductId,
                    MaterialId = MaterialId,
                    WeightKg = 0.50m
                });

            await dbContext.SaveChangesAsync();
        }

        public async Task<HttpResponseMessage> Send(
            string method,
            string path,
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

            return await client.SendAsync(request);
        }

        public async ValueTask DisposeAsync()
        {
            client.Dispose();
            await app.DisposeAsync();
        }
    }
}