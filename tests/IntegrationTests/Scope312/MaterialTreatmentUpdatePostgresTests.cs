using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs.Scope312;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;
using tests.IntegrationTests.PostgresTests.Infrastructure;
using Xunit;

namespace tests.IntegrationTests.Scope312;

/// <summary>
/// Verifies treatment updates against PostgreSQL.
/// Each test uses an isolated database and reads the result
/// through a new DbContext after the update.
/// </summary>
[Collection("db")]
public class MaterialTreatmentUpdatePostgresTests(
    PostgresFixture fixture)
{
    private static readonly Guid MaterialId = Guid.NewGuid();
    private static readonly Guid OtherMaterialId = Guid.NewGuid();
    private static readonly Guid OriginalTreatmentId = Guid.NewGuid();
    private static readonly Guid NewTreatmentId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid OtherProductId = Guid.NewGuid();

    [Fact]
    public async Task Update_persists_for_material_without_product_links()
    {
        var connectionString = await CreateDatabaseAsync(
            includeProductLinks: false);

        await using (var db = CreateContext(connectionString))
        {
            var controller = new MaterialsController(db);

            var result = await controller.UpdateTreatment(
                MaterialId,
                new UpdateMaterialTreatmentRequest
                {
                    TreatmentId = NewTreatmentId
                },
                CancellationToken.None);

            Assert.IsType<NoContentResult>(result);
        }

        await using var verificationDb = CreateContext(connectionString);

        var material = await verificationDb.Materials
            .AsNoTracking()
            .SingleAsync(row => row.Id == MaterialId);

        Assert.Equal("Koppar", material.Name);
        Assert.Equal(NewTreatmentId, material.EolTreatmentId);

        var otherMaterial = await verificationDb.Materials
            .AsNoTracking()
            .SingleAsync(row => row.Id == OtherMaterialId);

        Assert.Equal("Stål", otherMaterial.Name);
        Assert.Equal(
            OriginalTreatmentId,
            otherMaterial.EolTreatmentId);

        Assert.Equal(2, await verificationDb.Materials.CountAsync());
        Assert.Equal(2, await verificationDb.WasteTreatments.CountAsync());
        Assert.Empty(await verificationDb.SoldProducts.ToListAsync());
        Assert.Empty(await verificationDb.SoldProductMaterials.ToListAsync());
    }

    [Fact]
    public async Task Update_affects_all_linked_products_and_preserves_weights()
    {
        var connectionString = await CreateDatabaseAsync(
            includeProductLinks: true);

        await using (var db = CreateContext(connectionString))
        {
            var controller = new MaterialsController(db);

            var result = await controller.UpdateTreatment(
                MaterialId,
                new UpdateMaterialTreatmentRequest
                {
                    TreatmentId = NewTreatmentId
                },
                CancellationToken.None);

            Assert.IsType<NoContentResult>(result);
        }

        await using var verificationDb = CreateContext(connectionString);

        var queryService = new ProductMaterialQueryService(verificationDb);

        var firstProduct = await queryService.GetProductMaterialsAsync(
            ProductId);

        var secondProduct = await queryService.GetProductMaterialsAsync(
            OtherProductId);

        Assert.NotNull(firstProduct);
        Assert.NotNull(secondProduct);

        Assert.Equal("Testprodukt A", firstProduct.ProductName);
        Assert.Equal("TEST-TREATMENT-A", firstProduct.ArticleNo);
        Assert.Equal("Testprodukt B", secondProduct.ProductName);
        Assert.Equal("TEST-TREATMENT-B", secondProduct.ArticleNo);

        Assert.Equal(2, firstProduct.Materials.Count);
        Assert.Single(secondProduct.Materials);

        // Both products use the same material, with different weights.
        var firstProductMaterial = Assert.Single(
            firstProduct.Materials,
            material => material.MaterialId == MaterialId);

        Assert.Equal(
            new ProductMaterialResponse(
                MaterialId,
                "Koppar",
                0.15m,
                NewTreatmentId,
                "Energiåtervinning"),
            firstProductMaterial);

        var secondProductMaterial = Assert.Single(
            secondProduct.Materials,
            material => material.MaterialId == MaterialId);

        Assert.Equal(
            new ProductMaterialResponse(
                MaterialId,
                "Koppar",
                0.45m,
                NewTreatmentId,
                "Energiåtervinning"),
            secondProductMaterial);

        // A different material keeps its original treatment and weight.
        var unchangedMaterial = Assert.Single(
            firstProduct.Materials,
            material => material.MaterialId == OtherMaterialId);

        Assert.Equal(
            new ProductMaterialResponse(
                OtherMaterialId,
                "Stål",
                0.30m,
                OriginalTreatmentId,
                "Materialåtervinning"),
            unchangedMaterial);

        Assert.Equal(2, await verificationDb.SoldProducts.CountAsync());
        Assert.Equal(2, await verificationDb.Materials.CountAsync());
        Assert.Equal(2, await verificationDb.WasteTreatments.CountAsync());
        Assert.Equal(3, await verificationDb.SoldProductMaterials.CountAsync());
    }

    private async Task<string> CreateDatabaseAsync(
        bool includeProductLinks)
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        await PostgresFixture.ApplyMigrationsAsync(connectionString);

        await using var db = CreateContext(connectionString);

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

        if (includeProductLinks)
        {
            db.SoldProducts.AddRange(
                new SoldProduct
                {
                    Id = ProductId,
                    Name = "Testprodukt A",
                    ArticleNo = "TEST-TREATMENT-A",
                    MeasurementQuality = "estimated"
                },
                new SoldProduct
                {
                    Id = OtherProductId,
                    Name = "Testprodukt B",
                    ArticleNo = "TEST-TREATMENT-B",
                    MeasurementQuality = "estimated"
                });

            db.SoldProductMaterials.AddRange(
                new SoldProductMaterial
                {
                    ProductId = ProductId,
                    MaterialId = MaterialId,
                    WeightKg = 0.15m
                },
                new SoldProductMaterial
                {
                    ProductId = OtherProductId,
                    MaterialId = MaterialId,
                    WeightKg = 0.45m
                },
                new SoldProductMaterial
                {
                    ProductId = ProductId,
                    MaterialId = OtherMaterialId,
                    WeightKg = 0.30m
                });
        }

        await db.SaveChangesAsync();

        return connectionString;
    }

    private static ApplicationDbContext CreateContext(
        string connectionString)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }
}