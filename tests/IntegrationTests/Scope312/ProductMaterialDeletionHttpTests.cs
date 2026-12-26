using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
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
using tests.IntegrationTests.PostgresTests.Infrastructure;
using Xunit;

namespace tests.IntegrationTests.Scope312;

/// <summary>
/// HTTP tests for removing material connections from products.
/// Uses TestServer and PostgreSQL to exercise the real database DELETE.
/// Each test gets an isolated database in the shared test container.
/// </summary>
[Collection("db")]
public class ProductMaterialDeletionHttpTests(PostgresFixture fixture)
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid OtherProductId = Guid.NewGuid();
    private static readonly Guid MaterialId = Guid.NewGuid();
    private static readonly Guid OtherMaterialId = Guid.NewGuid();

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
        Permission.ReadSoldProductEndOfLife,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.WriteSoldProductEndOfLife,
        HttpStatusCode.NoContent)]
    public async Task Delete_requires_Scope_312_write_permission(
        bool loggedIn,
        Permission? permission,
        HttpStatusCode expectedStatus)
    {
        await using var api = await TestApi.Start(
            fixture,
            permission.HasValue ? [permission.Value] : []);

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
            fixture,
            [
                Permission.ReadSoldProductEndOfLife,
                Permission.WriteSoldProductEndOfLife
            ]);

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
            fixture,
            [Permission.WriteSoldProductEndOfLife]);

        // Both existing IDs below are valid, but they are not linked.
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
            fixture,
            [Permission.WriteSoldProductEndOfLife]);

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

    [Fact]
    public async Task Concurrent_deletes_return_204_and_404()
    {
        await using var api = await TestApi.Start(
            fixture,
            [Permission.WriteSoldProductEndOfLife],
            new ConcurrentDeleteInterceptor());

        var path = $"/api/product-materials/{ProductId}/{MaterialId}";

        var firstRequest = api.Send("DELETE", path);
        var secondRequest = api.Send("DELETE", path);

        await Task.WhenAll(firstRequest, secondRequest);

        using var firstResponse = await firstRequest;
        using var secondResponse = await secondRequest;

        var statuses = new[]
        {
            firstResponse.StatusCode,
            secondResponse.StatusCode
        }
        .OrderBy(status => (int)status)
        .ToArray();

        Assert.Equal(
            new[]
            {
                HttpStatusCode.NoContent,
                HttpStatusCode.NotFound
            },
            statuses);

        using var scope = api.Services.CreateScope();
        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        Assert.False(await dbContext.SoldProductMaterials
            .AnyAsync(row =>
                row.ProductId == ProductId &&
                row.MaterialId == MaterialId));

        Assert.Equal(2, await dbContext.SoldProductMaterials.CountAsync());
        Assert.Equal(2, await dbContext.SoldProducts.CountAsync());
        Assert.Equal(2, await dbContext.Materials.CountAsync());
    }

    private sealed class TestApi(
        WebApplication app,
        HttpClient client) : IAsyncDisposable
    {
        public IServiceProvider Services => app.Services;

        public static async Task<TestApi> Start(
            PostgresFixture fixture,
            Permission[] permissions,
            DbCommandInterceptor? interceptor = null)
        {
            var connectionString = await fixture.CreateDatabaseAsync();
            await PostgresFixture.ApplyMigrationsAsync(connectionString);

            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            builder.Logging.ClearProviders();

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseNpgsql(connectionString);

                if (interceptor is not null)
                {
                    options.AddInterceptors(interceptor);
                }
            });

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

    /// <summary>
    /// Forces the two requests to overlap at the database.
    /// With the old implementation, both SELECTs see the link before either
    /// request can delete it. With ExecuteDeleteAsync, both DELETE commands
    /// are ready before they are released.
    /// </summary>
    private sealed class ConcurrentDeleteInterceptor : DbCommandInterceptor
    {
        private readonly TaskCompletionSource<bool> bothArrived =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        private int arrivals;

        public override async ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command,
            CommandExecutedEventData eventData,
            DbDataReader result,
            CancellationToken cancellationToken = default)
        {
            if (IsMaterialCommand(command, "SELECT"))
            {
                await WaitForBothAsync(cancellationToken);
            }

            return result;
        }

        public override async ValueTask<InterceptionResult<int>>
            NonQueryExecutingAsync(
                DbCommand command,
                CommandEventData eventData,
                InterceptionResult<int> result,
                CancellationToken cancellationToken = default)
        {
            if (IsMaterialCommand(command, "DELETE"))
            {
                await WaitForBothAsync(cancellationToken);
            }

            return result;
        }

        private static bool IsMaterialCommand(
            DbCommand command,
            string keyword)
        {
            return command.CommandText.TrimStart()
                       .StartsWith(
                           keyword,
                           StringComparison.OrdinalIgnoreCase)
                   && command.CommandText.Contains(
                       "sold_product_material",
                       StringComparison.OrdinalIgnoreCase);
        }

        private async Task WaitForBothAsync(
            CancellationToken cancellationToken)
        {
            if (Interlocked.Increment(ref arrivals) == 2)
            {
                bothArrived.TrySetResult(true);
            }

            await bothArrived.Task.WaitAsync(
                TimeSpan.FromSeconds(15),
                cancellationToken);
        }
    }
}