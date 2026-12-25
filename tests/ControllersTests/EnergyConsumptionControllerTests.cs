using FluentAssertions;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Models;

namespace tests.ControllersTests;

public class EnergyConsumptionControllerTests
{
    /// <summary>
    /// Tests the GetEnergyConsumption method of the EnergyConsumptionController class to make sure only products sold in the requested year are included.
    /// </summary>
    [Fact]
    public async Task GetEnergyConsumption_only_includes_products_sold_in_the_requested_year()
    {
        using var dbContext = TestDatabase.Create();
        var soldIn2025 = AddProduct(dbContext, "Fläkt 2025");
        var soldIn2024 = AddProduct(dbContext, "Fläkt 2024");
        AddMaterialLine(dbContext, soldIn2025, quantity: 1, date: new DateOnly(2025, 6, 1));
        AddMaterialLine(dbContext, soldIn2024, quantity: 1, date: new DateOnly(2024, 12, 31));
        await dbContext.SaveChangesAsync();

        var report = await new EnergyConsumptionController(dbContext).GetEnergyConsumption(2025);

        report.Products.Should().ContainSingle().Which.Name.Should().Be("Fläkt 2025");
    }

    /// <summary>
    /// Tests the GetEnergyConsumption method of the EnergyConsumptionController class to make sure the quantity is summed from all material lines in the year.
    /// </summary>
    [Fact]
    public async Task GetEnergyConsumption_sums_quantity_from_all_material_lines_in_the_year()
    {
        using var dbContext = TestDatabase.Create();
        var product = AddProduct(dbContext, "Fläkt A");
        AddMaterialLine(dbContext, product, quantity: 2, date: new DateOnly(2025, 1, 1));
        AddMaterialLine(dbContext, product, quantity: 3, date: new DateOnly(2025, 12, 31));
        AddMaterialLine(dbContext, product, quantity: 100, date: new DateOnly(2026, 1, 1));   // next year, not counted
        await dbContext.SaveChangesAsync();

        var report = await new EnergyConsumptionController(dbContext).GetEnergyConsumption(2025);

        report.Products.Single().Quantity.Should().Be(5);
        report.TotalActivityKwh.Should().Be(2500);   // 5 × 50 × 10
    }

    /// <summary>
    /// Tests the GetEnergyConsumption method of the EnergyConsumptionController class to make sure an empty report is returned when nothing was sold that year.
    /// </summary>
    [Fact]
    public async Task GetEnergyConsumption_returns_empty_report_when_nothing_was_sold()
    {
        using var dbContext = TestDatabase.Create();

        var report = await new EnergyConsumptionController(dbContext).GetEnergyConsumption(2025);

        report.Year.Should().Be(2025);
        report.TotalActivityKwh.Should().Be(0);
        report.Products.Should().BeEmpty();
        report.Groups.Should().BeEmpty();
    }

    /// <summary>
    /// Tests the GetAtmozExport method to make sure it covers the whole calendar year and gives one row per product group.
    /// </summary>
    [Fact]
    public async Task GetAtmozExport_gives_one_row_per_group_for_the_whole_year()
    {
        using var dbContext = TestDatabase.Create();
        var group = new ProductGroup { Id = Guid.NewGuid(), Name = "Fläktar" };
        dbContext.ProductGroups.Add(group);
        var fanA = AddProduct(dbContext, "Fläkt A");
        var fanB = AddProduct(dbContext, "Fläkt B");
        fanA.GroupId = fanB.GroupId = group.Id;
        AddMaterialLine(dbContext, fanA, quantity: 1, date: new DateOnly(2025, 1, 1));
        AddMaterialLine(dbContext, fanB, quantity: 2, date: new DateOnly(2025, 12, 31));
        AddMaterialLine(dbContext, fanA, quantity: 100, date: new DateOnly(2024, 12, 31));   // previous year, not counted
        await dbContext.SaveChangesAsync();

        var export = await new EnergyConsumptionController(dbContext).GetAtmozExport(2025);

        export.Year.Should().Be(2025);
        var row = export.Rows.Should().ContainSingle().Subject;
        row.ProductType.Should().Be("Fläktar");
        row.ActivityData.Should().Be(1500);   // 3 × 50 × 10
        export.TotalActivityKwh.Should().Be(1500);
    }

    /// <summary>
    /// Tests the GetAtmozExport method to make sure a product missing data is listed as incomplete instead of disappearing.
    /// </summary>
    [Fact]
    public async Task GetAtmozExport_lists_incomplete_products_instead_of_exporting_them()
    {
        using var dbContext = TestDatabase.Create();
        var withoutGroup = AddProduct(dbContext, "Pump utan grupp");
        AddMaterialLine(dbContext, withoutGroup, quantity: 1, date: new DateOnly(2025, 6, 1));
        await dbContext.SaveChangesAsync();

        var export = await new EnergyConsumptionController(dbContext).GetAtmozExport(2025);

        export.Rows.Should().BeEmpty();
        var incomplete = export.IncompleteProducts.Should().ContainSingle().Subject;
        incomplete.Name.Should().Be("Pump utan grupp");
        incomplete.Missing.Should().Equal("group");
    }

    /// <summary>
    /// Tests the GetAtmozExport method to make sure a product with no energy use is not listed as incomplete, since it never gives a row.
    /// </summary>
    [Fact]
    public async Task GetAtmozExport_does_not_list_products_without_energy_use_as_incomplete()
    {
        using var dbContext = TestDatabase.Create();
        var passive = AddProduct(dbContext, "Passiv del utan grupp");
        passive.KwhPerYear = 0;
        AddMaterialLine(dbContext, passive, quantity: 1, date: new DateOnly(2025, 6, 1));
        await dbContext.SaveChangesAsync();

        var export = await new EnergyConsumptionController(dbContext).GetAtmozExport(2025);

        export.IncompleteProducts.Should().BeEmpty();
    }

    /// <summary>
    /// Tests the GetAtmozExport method to make sure a product with only zero quantities that year is not listed as incomplete.
    /// </summary>
    [Fact]
    public async Task GetAtmozExport_does_not_list_products_with_zero_quantity_as_incomplete()
    {
        using var dbContext = TestDatabase.Create();
        var unsold = AddProduct(dbContext, "Osåld pump");
        AddMaterialLine(dbContext, unsold, quantity: 0, date: new DateOnly(2025, 6, 1));
        await dbContext.SaveChangesAsync();

        var export = await new EnergyConsumptionController(dbContext).GetAtmozExport(2025);

        export.IncompleteProducts.Should().BeEmpty();
    }

    /// <summary>
    /// Tests the GetAtmozExport method to make sure a measured product sold in estimated quantities is exported as estimated.
    /// </summary>
    [Fact]
    public async Task GetAtmozExport_reports_estimated_quantities_as_estimated()
    {
        using var dbContext = TestDatabase.Create();
        var group = new ProductGroup { Id = Guid.NewGuid(), Name = "Fläktar" };
        dbContext.ProductGroups.Add(group);
        var countedFan = AddProduct(dbContext, "Fläkt räknad");
        var guessedFan = AddProduct(dbContext, "Fläkt gissad");
        foreach (var fan in new[] { countedFan, guessedFan })
        {
            fan.GroupId = group.Id;
            fan.MeasurementQuality = "measured";
        }
        AddMaterialLine(dbContext, countedFan, quantity: 1, date: new DateOnly(2025, 3, 1));
        AddMaterialLine(dbContext, guessedFan, quantity: 1, date: new DateOnly(2025, 3, 1), measurementQuality: "estimated");
        await dbContext.SaveChangesAsync();

        var export = await new EnergyConsumptionController(dbContext).GetAtmozExport(2025);

        export.Rows.Select(row => (row.MeasuredOrEstimated, row.ActivityData))
            .Should().Equal(("Uppmätt", 500m), ("Uppskattat", 500m));
    }

    /// <summary>
    /// Test helper: adds a product that uses 50 kWh/year for 10 years.
    /// </summary>
    private static SoldProduct AddProduct(ApplicationDbContext dbContext, string name)
    {
        var product = new SoldProduct
        {
            Id = Guid.NewGuid(),
            Name = name,
            KwhPerYear = 50,
            LifetimeYears = 10,
            MeasurementQuality = "estimated"
        };
        dbContext.SoldProducts.Add(product);
        return product;
    }

    /// <summary>
    /// Test helper: adds one sale (material line from Mobigo) of a product on a given date.
    /// </summary>
    private static void AddMaterialLine(
        ApplicationDbContext dbContext, SoldProduct product, decimal quantity, DateOnly date, string measurementQuality = "measured")
    {
        dbContext.MobigoMaterialLines.Add(new MobigoMaterialLine
        {
            Id = Guid.NewGuid(),
            ProductId = product.Id,
            Quantity = quantity,
            Date = date,
            MeasurementQuality = measurementQuality
        });
    }
}