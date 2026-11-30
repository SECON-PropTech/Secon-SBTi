using FluentAssertions;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;
using Xunit;

namespace tests.ServicesTests;

public class ProductMaterialQueryServiceTests
{
    private static ProductMaterialQueryService CreateSut(ApplicationDbContext db) => new(db);

    /*******************Seeding helpers***********************/
    private static WasteTreatment AddTreatment(ApplicationDbContext db, string name)
    {
        var treatment = new WasteTreatment { Id = Guid.NewGuid(), Name = name };
        db.WasteTreatments.Add(treatment);
        return treatment;
    }

    private static Material AddMaterial(ApplicationDbContext db, string name, WasteTreatment treatment, Guid? id = null)
    {
        var material = new Material
        {
            Id = id ?? Guid.NewGuid(),
            Name = name,
            EolTreatmentId = treatment.Id,
            EolTreatment = treatment
        };
        db.Materials.Add(material);
        return material;
    }

    private static SoldProduct AddProduct(ApplicationDbContext db, string name, string? articleNo = null, Guid? id = null)
    {
        var product = new SoldProduct
        {
            Id = id ?? Guid.NewGuid(),
            Name = name,
            ArticleNo = articleNo,
            MeasurementQuality = "estimated"
        };
        db.SoldProducts.Add(product);
        return product;
    }

    private static void Link(ApplicationDbContext db, SoldProduct product, Material material, decimal weightKg)
    {
        db.SoldProductMaterials.Add(new SoldProductMaterial
        {
            ProductId = product.Id,
            MaterialId = material.Id,
            WeightKg = weightKg
        });
    }

    private static async Task SaveAsync(ApplicationDbContext db)
    {
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    private static Guid FixedId(int number) => Guid.Parse($"00000000-0000-0000-0000-{number:D12}");

    /******************GetProductMaterialsAsync*********************/
    [Fact]
    public async Task GetProductMaterialsAsync_UnknownProduct_ReturnsNull()
    {
        using var db = TestDatabase.Create();
        AddProduct(db, "Fläkt A");
        await SaveAsync(db);
        var result = await CreateSut(db).GetProductMaterialsAsync(Guid.NewGuid());
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetProductMaterialsAsync_ReturnsProductAndMappedMaterials()
    {
        using var db = TestDatabase.Create();
        var recycling = AddTreatment(db, "Materialåtervinning");
        var landfill = AddTreatment(db, "Deponi");
        var plastic = AddMaterial(db, "Plast", recycling);
        var steel = AddMaterial(db, "Stål", landfill);
        var product = AddProduct(db, "Fläkt A", "ART-1");
        Link(db, product, plastic, 2.5m);
        Link(db, product, steel, 10m);
        await SaveAsync(db);

        var result = await CreateSut(db).GetProductMaterialsAsync(product.Id);

        result.Should().NotBeNull();
        result!.ProductId.Should().Be(product.Id);
        result.ProductName.Should().Be("Fläkt A");
        result.ArticleNo.Should().Be("ART-1");
        result.Materials.Should().HaveCount(2);

        var plasticRow = result.Materials.Single(material => material.MaterialName == "Plast");
        plasticRow.MaterialId.Should().Be(plastic.Id);
        plasticRow.WeightKg.Should().Be(2.5m);
        plasticRow.TreatmentId.Should().Be(recycling.Id);
        plasticRow.TreatmentName.Should().Be("Materialåtervinning");

        var steelRow = result.Materials.Single(material => material.MaterialName == "Stål");
        steelRow.MaterialId.Should().Be(steel.Id);
        steelRow.WeightKg.Should().Be(10m);
        steelRow.TreatmentId.Should().Be(landfill.Id);
        steelRow.TreatmentName.Should().Be("Deponi");
    }

    [Fact]
    public async Task GetProductMaterialsAsync_ProductWithoutArticleNo_ReturnsNullArticleNo()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db, "Fläkt A", articleNo: null);
        await SaveAsync(db);
        var result = await CreateSut(db).GetProductMaterialsAsync(product.Id);
        result!.ArticleNo.Should().BeNull();
    }

    [Fact]
    public async Task GetProductMaterialsAsync_ProductWithoutMaterials_ReturnsEmptyList()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db, "Fläkt A");
        await SaveAsync(db);
        var result = await CreateSut(db).GetProductMaterialsAsync(product.Id);
        result.Should().NotBeNull();
        result!.Materials.Should().BeEmpty();
    }

    [Fact]
    public async Task GetProductMaterialsAsync_SortsMaterialsByName()
    {
        using var db = TestDatabase.Create();
        var treatment = AddTreatment(db, "Materialåtervinning");
        var product = AddProduct(db, "Fläkt A");
        Link(db, product, AddMaterial(db, "Stål", treatment), 1m);
        Link(db, product, AddMaterial(db, "Aluminium", treatment), 1m);
        Link(db, product, AddMaterial(db, "Plast", treatment), 1m);
        await SaveAsync(db);

        var result = await CreateSut(db).GetProductMaterialsAsync(product.Id);
        result!.Materials.Select(material => material.MaterialName)
            .Should().Equal("Aluminium", "Plast", "Stål");
    }

    [Fact]
    public async Task GetProductMaterialsAsync_MaterialsWithSameName_AreSortedByMaterialId()
    {
        using var db = TestDatabase.Create();
        var treatment = AddTreatment(db, "Materialåtervinning");
        var product = AddProduct(db, "Fläkt A");
        var second = AddMaterial(db, "Plast", treatment, FixedId(2));
        var first = AddMaterial(db, "Plast", treatment, FixedId(1));
        Link(db, product, second, 2m);
        Link(db, product, first, 1m);
        await SaveAsync(db);

        var result = await CreateSut(db).GetProductMaterialsAsync(product.Id);
        result!.Materials.Select(material => material.MaterialId).Should().Equal(first.Id, second.Id);
    }

    [Fact]
    public async Task GetProductMaterialsAsync_OnlyReturnsMaterialsOfTheRequestedProduct()
    {
        using var db = TestDatabase.Create();
        var treatment = AddTreatment(db, "Materialåtervinning");
        var plastic = AddMaterial(db, "Plast", treatment);
        var steel = AddMaterial(db, "Stål", treatment);
        var wanted = AddProduct(db, "Fläkt A");
        var other = AddProduct(db, "Pump B");
        Link(db, wanted, plastic, 1m);
        Link(db, other, steel, 5m);
        await SaveAsync(db);

        var result = await CreateSut(db).GetProductMaterialsAsync(wanted.Id);
        result!.Materials.Should().ContainSingle().Which.MaterialName.Should().Be("Plast");
    }

    [Fact]
    public async Task GetProductMaterialsAsync_SameMaterialOnTwoProducts_KeepsEachProductsWeight()
    {
        using var db = TestDatabase.Create();
        var treatment = AddTreatment(db, "Materialåtervinning");
        var plastic = AddMaterial(db, "Plast", treatment);
        var fan = AddProduct(db, "Fläkt A");
        var pump = AddProduct(db, "Pump B");
        Link(db, fan, plastic, 1.5m);
        Link(db, pump, plastic, 7m);
        await SaveAsync(db);

        var fanResult = await CreateSut(db).GetProductMaterialsAsync(fan.Id);
        var pumpResult = await CreateSut(db).GetProductMaterialsAsync(pump.Id);
        fanResult!.Materials.Single().WeightKg.Should().Be(1.5m);
        pumpResult!.Materials.Single().WeightKg.Should().Be(7m);
    }

    [Fact]
    public async Task GetProductMaterialsAsync_CancelledToken_ThrowsOperationCanceled()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db, "Fläkt A");
        await SaveAsync(db);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var act = () => CreateSut(db).GetProductMaterialsAsync(product.Id, cancellation.Token);
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    /**********************GetAllProductMaterialsAsync************************/
    [Fact]
    public async Task GetAllProductMaterialsAsync_NoProducts_ReturnsEmptyList()
    {
        using var db = TestDatabase.Create();
        var result = await CreateSut(db).GetAllProductMaterialsAsync();
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllProductMaterialsAsync_SortsProductsByName()
    {
        using var db = TestDatabase.Create();
        AddProduct(db, "Pump");
        AddProduct(db, "Fläkt");
        AddProduct(db, "Värmare");
        await SaveAsync(db);

        var result = await CreateSut(db).GetAllProductMaterialsAsync();
        result.Select(product => product.ProductName).Should().Equal("Fläkt", "Pump", "Värmare");
    }

    [Fact]
    public async Task GetAllProductMaterialsAsync_ProductsWithSameName_AreSortedById()
    {
        using var db = TestDatabase.Create();
        AddProduct(db, "Fläkt", id: FixedId(2));
        AddProduct(db, "Fläkt", id: FixedId(1));
        await SaveAsync(db);
        var result = await CreateSut(db).GetAllProductMaterialsAsync();
        result.Select(product => product.ProductId).Should().Equal(FixedId(1), FixedId(2));
    }

    [Fact]
    public async Task GetAllProductMaterialsAsync_IncludesProductsWithoutMaterialsAsEmptyLists()
    {
        using var db = TestDatabase.Create();
        var treatment = AddTreatment(db, "Materialåtervinning");
        var withMaterial = AddProduct(db, "Fläkt");
        AddProduct(db, "Pump");
        Link(db, withMaterial, AddMaterial(db, "Plast", treatment), 1m);
        await SaveAsync(db);

        var result = await CreateSut(db).GetAllProductMaterialsAsync();
        result.Should().HaveCount(2);
        result.Single(product => product.ProductName == "Fläkt").Materials.Should().HaveCount(1);
        result.Single(product => product.ProductName == "Pump").Materials.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllProductMaterialsAsync_GivesEachProductItsOwnSortedMaterials()
    {
        using var db = TestDatabase.Create();
        var recycling = AddTreatment(db, "Materialåtervinning");
        var landfill = AddTreatment(db, "Deponi");
        var plastic = AddMaterial(db, "Plast", recycling);
        var steel = AddMaterial(db, "Stål", landfill);
        var aluminium = AddMaterial(db, "Aluminium", recycling);
        var fan = AddProduct(db, "Fläkt", "ART-1");
        var pump = AddProduct(db, "Pump", "ART-2");
        Link(db, fan, steel, 10m);
        Link(db, fan, plastic, 2m);
        Link(db, pump, aluminium, 4m);
        await SaveAsync(db);

        var result = await CreateSut(db).GetAllProductMaterialsAsync();

        var fanResult = result.Single(product => product.ProductId == fan.Id);
        fanResult.ArticleNo.Should().Be("ART-1");
        fanResult.Materials.Select(material => material.MaterialName).Should().Equal("Plast", "Stål");
        fanResult.Materials.Select(material => material.WeightKg).Should().Equal(2m, 10m);
        fanResult.Materials.Select(material => material.TreatmentName).Should().Equal("Materialåtervinning", "Deponi");

        var pumpResult = result.Single(product => product.ProductId == pump.Id);
        pumpResult.ArticleNo.Should().Be("ART-2");
        pumpResult.Materials.Should().ContainSingle();
        pumpResult.Materials.Single().MaterialName.Should().Be("Aluminium");
        pumpResult.Materials.Single().TreatmentId.Should().Be(recycling.Id);
    }
}