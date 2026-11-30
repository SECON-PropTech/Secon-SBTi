using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs.Scope312;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;
using Xunit;

namespace tests.ControllersTests;

/// <summary>
/// Unit tests for ProductMaterialsController (Scope 3.12).
/// ProductMaterialQueryService is sealed and has no interface, so it cannot be mocked.
/// Therefore, the tests use the real service with TestDatabase (InMemory), 
/// following the same approach as the other controller tests.
/// </summary>
public class ProductMaterialsControllerTests
{
    private static ProductMaterialsController CreateController(ApplicationDbContext db) =>
        new(new ProductMaterialQueryService(db));

    /***********************Seeding helpers***********************/
    private static SoldProduct AddProduct(ApplicationDbContext db, string name, string? articleNo = null)
    {
        var product = new SoldProduct
        {
            Id = Guid.NewGuid(),
            Name = name,
            ArticleNo = articleNo,
            MeasurementQuality = "estimated"
        };
        db.SoldProducts.Add(product);
        return product;
    }

    private static Material AddMaterial(ApplicationDbContext db, string name, string treatmentName)
    {
        var treatment = new WasteTreatment { Id = Guid.NewGuid(), Name = treatmentName };
        var material = new Material
        {
            Id = Guid.NewGuid(),
            Name = name,
            EolTreatmentId = treatment.Id,
            EolTreatment = treatment
        };
        db.Materials.Add(material);
        return material;
    }

    private static void Link(ApplicationDbContext db, SoldProduct product, Material material, decimal weightKg) =>
        db.SoldProductMaterials.Add(new SoldProductMaterial
        {
            ProductId = product.Id,
            MaterialId = material.Id,
            WeightKg = weightKg
        });

    private static async Task SaveAsync(ApplicationDbContext db)
    {
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    /***********************GetProductMaterials************************/
    [Fact]
    public async Task GetProductMaterials_UnknownProduct_ReturnsNotFound()
    {
        using var db = TestDatabase.Create();
        AddProduct(db, "Fläkt A");
        await SaveAsync(db);
        var result = await CreateController(db).GetProductMaterials(Guid.NewGuid(), CancellationToken.None);
        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetProductMaterials_ExistingProduct_ReturnsOkWithProductAndMaterials()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db, "Fläkt A", "ART-1");
        var plastic = AddMaterial(db, "Plast", "Materialåtervinning");
        Link(db, product, plastic, 2.5m);
        await SaveAsync(db);

        var result = await CreateController(db).GetProductMaterials(product.Id, CancellationToken.None);
        var response = result.Result.Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeOfType<ProductMaterialsResponse>().Subject;
        response.ProductId.Should().Be(product.Id);
        response.ProductName.Should().Be("Fläkt A");
        response.ArticleNo.Should().Be("ART-1");

        var material = response.Materials.Should().ContainSingle().Subject;
        material.MaterialId.Should().Be(plastic.Id);
        material.MaterialName.Should().Be("Plast");
        material.WeightKg.Should().Be(2.5m);
        material.TreatmentName.Should().Be("Materialåtervinning");
    }

    [Fact]
    public async Task GetProductMaterials_ProductWithoutMaterials_ReturnsOkWithEmptyListAndNotNotFound()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db, "Fläkt A");
        await SaveAsync(db);

        var result = await CreateController(db).GetProductMaterials(product.Id, CancellationToken.None);
        var response = result.Result.Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeOfType<ProductMaterialsResponse>().Subject;
        response.Materials.Should().BeEmpty();
    }

    [Fact]
    public async Task GetProductMaterials_CancelledToken_ThrowsOperationCanceled()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db, "Fläkt A");
        await SaveAsync(db);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var act = () => CreateController(db).GetProductMaterials(product.Id, cancellation.Token);
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    /****************GetAllProductMaterials*******************/

    [Fact]
    public async Task GetAllProductMaterials_NoProducts_ReturnsOkWithEmptyList()
    {
        using var db = TestDatabase.Create();
        var result = await CreateController(db).GetAllProductMaterials(CancellationToken.None);
        var products = result.Result.Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeAssignableTo<IReadOnlyList<ProductMaterialsResponse>>().Subject;
        products.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllProductMaterials_ReturnsAllProductsSortedByNameWithTheirMaterials()
    {
        using var db = TestDatabase.Create();
        var pump = AddProduct(db, "Pump");
        var fan = AddProduct(db, "Fläkt");
        AddProduct(db, "Värmare");
        Link(db, fan, AddMaterial(db, "Plast", "Materialåtervinning"), 2m);
        Link(db, pump, AddMaterial(db, "Stål", "Deponi"), 10m);
        await SaveAsync(db);

        var result = await CreateController(db).GetAllProductMaterials(CancellationToken.None);
        var products = result.Result.Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeAssignableTo<IReadOnlyList<ProductMaterialsResponse>>().Subject;
        products.Select(product => product.ProductName).Should().Equal("Fläkt", "Pump", "Värmare");
        products[0].Materials.Should().ContainSingle().Which.MaterialName.Should().Be("Plast");
        products[1].Materials.Should().ContainSingle().Which.MaterialName.Should().Be("Stål");
        products[2].Materials.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllProductMaterials_CancelledToken_ThrowsOperationCanceled()
    {
        using var db = TestDatabase.Create();
        AddProduct(db, "Fläkt A");
        await SaveAsync(db);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var act = () => CreateController(db).GetAllProductMaterials(cancellation.Token);
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    /****************Routing*******************/

    [Fact]
    public void Controller_IsApiControllerWithExpectedRoute()
    {
        var type = typeof(ProductMaterialsController);
        type.Should().BeDecoratedWith<ApiControllerAttribute>();
        type.Should().BeDecoratedWith<RouteAttribute>(attribute => attribute.Template == "api/product-materials");
    }

    [Fact]
    public void Endpoints_UseExpectedHttpMethodsAndRoutes()
    {
        var type = typeof(ProductMaterialsController);

        type.GetMethod(nameof(ProductMaterialsController.GetProductMaterials))!
            .Should().BeDecoratedWith<HttpGetAttribute>(attribute => attribute.Template == "{productId:guid}");
        type.GetMethod(nameof(ProductMaterialsController.GetAllProductMaterials))!
            .Should().BeDecoratedWith<HttpGetAttribute>(attribute => attribute.Template == null);
    }
}