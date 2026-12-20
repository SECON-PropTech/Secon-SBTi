using FluentAssertions;
using SeconSbtiBackend.Calculations;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Models;

namespace tests.CalculationsTests;

public class EnergyConsumptionCalculatorTests
{
    /// <summary>
    /// Tests the CalculateActivityKwh method of the EnergyConsumptionCalculator class to make sure math is correct.
    /// </summary>
    [Fact]
    public void CalculateActivityKwh_multiplies_quantity_kwh_and_lifetime()
    {
        EnergyConsumptionCalculator.CalculateActivityKwh(10, 50, 15).Should().Be(7500);
    }

    /// <summary>
    /// Tests the CalculateActivityKwh method of the EnergyConsumptionCalculator class to make sure it returns null when kWh/year is missing.
    /// </summary>
    [Fact]
    public void CalculateActivityKwh_is_null_when_kwh_is_missing()
    {
        EnergyConsumptionCalculator.CalculateActivityKwh(10, null, 15).Should().BeNull();
    }

    /// <summary>
    /// Tests the CalculateActivityKwh method of the EnergyConsumptionCalculator class to make sure it returns null when lifetime is missing.
    /// </summary>
    [Fact]
    public void CalculateActivityKwh_is_null_when_lifetime_is_missing()
    {
        EnergyConsumptionCalculator.CalculateActivityKwh(10, 50, null).Should().BeNull();
    }

    /// <summary>
    /// Tests the CalculateActivityKwh method of the EnergyConsumptionCalculator class to make sure it returns 0 when kWh/year is 0, even if lifetime is missing.
    /// </summary>
    [Fact]
    public void CalculateActivityKwh_is_zero_when_kwh_is_zero_even_without_lifetime()
    {
        EnergyConsumptionCalculator.CalculateActivityKwh(10, 0, null).Should().Be(0);
    }

    /// <summary>
    /// Tests the FindMissingFields method of the EnergyConsumptionCalculator class to make sure it returns an empty list when the product is complete.
    /// </summary>
    [Fact]
    public void FindMissingFields_is_empty_when_product_is_complete()
    {
        EnergyConsumptionCalculator.FindMissingFields(50, 15, Guid.NewGuid()).Should().BeEmpty();
    }

    /// <summary>
    /// Tests the FindMissingFields method of the EnergyConsumptionCalculator class to make sure it lists everything that is missing for a new product.
    /// </summary>
    [Fact]
    public void FindMissingFields_lists_everything_for_a_new_product()
    {
        EnergyConsumptionCalculator.FindMissingFields(null, null, null).Should().Equal("kwh", "lifetime", "group");
    }

    /// <summary>
    /// Tests the FindMissingFields method of the EnergyConsumptionCalculator class to make sure lifetime is not required when kWh/year is 0.
    /// </summary>
    [Fact]
    public void FindMissingFields_does_not_require_lifetime_when_kwh_is_zero()
    {
        EnergyConsumptionCalculator.FindMissingFields(0, null, Guid.NewGuid()).Should().BeEmpty();
    }

    /// <summary>
    /// Test helper: product group shared by the test products.
    /// </summary>
    private static readonly ProductGroup FansGroup = new() { Id = Guid.NewGuid(), Name = "Fläktar" };

    /// <summary>
    /// Test helper: creates a sold product with only the fields the calculator needs.
    /// </summary>
    private static SoldProduct CreateProduct(string name, decimal? kwhPerYear, decimal? lifetimeYears, ProductGroup? group) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        KwhPerYear = kwhPerYear,
        LifetimeYears = lifetimeYears,
        GroupId = group?.Id,
        Group = group,
        MeasurementQuality = "estimated"
    };

    /// <summary>
    /// Test helper: two complete fans, one fan missing kWh and one pump without a group. Total 5000 kWh.
    /// </summary>
    private static EnergyConsumptionResponse CreateSampleReport() => EnergyConsumptionCalculator.BuildReport(2025,
    [
        (CreateProduct("Fläkt A", 50, 10, FansGroup), 2),         // 2 × 50 × 10 = 1000 kWh
        (CreateProduct("Fläkt B", 100, 10, FansGroup), 3),        // 3 × 100 × 10 = 3000 kWh
        (CreateProduct("Fläkt C", null, 10, FansGroup), 5),       // missing kWh, not counted
        (CreateProduct("Pump utan grupp", 10, 10, null), 10)      // 10 × 10 × 10 = 1000 kWh
    ]);

    /// <summary>
    /// Tests the BuildReport method of the EnergyConsumptionCalculator class to make sure the total only includes products with a calculated activity.
    /// </summary>
    [Fact]
    public void BuildReport_total_only_counts_products_with_activity()
    {
        CreateSampleReport().TotalActivityKwh.Should().Be(5000);
    }

    /// <summary>
    /// Tests the BuildReport method of the EnergyConsumptionCalculator class to make sure a group gets the right sum, share, product count and number of incomplete products.
    /// </summary>
    [Fact]
    public void BuildReport_sums_group_and_counts_incomplete_products()
    {
        var fansSummary = CreateSampleReport().Groups.Single(groupSummary => groupSummary.GroupName == "Fläktar");

        fansSummary.ActivityKwh.Should().Be(4000);
        fansSummary.SharePercent.Should().Be(80);
        fansSummary.ProductCount.Should().Be(3);
        fansSummary.IncompleteCount.Should().Be(1);
    }

    /// <summary>
    /// Tests the BuildReport method of the EnergyConsumptionCalculator class to make sure products without a group end up in "Ingen grupp".
    /// </summary>
    [Fact]
    public void BuildReport_puts_products_without_group_in_ingen_grupp()
    {
        var noGroupSummary = CreateSampleReport().Groups.Single(groupSummary => groupSummary.GroupId == null);

        noGroupSummary.GroupName.Should().Be("Ingen grupp");
        noGroupSummary.SharePercent.Should().Be(20);
    }

    /// <summary>
    /// Tests the BuildReport method of the EnergyConsumptionCalculator class to make sure the share is 0 instead of dividing by zero when no product has activity.
    /// </summary>
    [Fact]
    public void BuildReport_gives_zero_share_when_nothing_has_activity()
    {
        var report = EnergyConsumptionCalculator.BuildReport(2025, [(CreateProduct("Okänd produkt", null, null, FansGroup), 1)]);

        report.Groups.Single().SharePercent.Should().Be(0);
    }

    /// <summary>
    /// Tests the BuildAtmozRows method to make sure complete products are summed per group, and products missing data or a group are left out.
    /// </summary>
    [Fact]
    public void BuildAtmozRows_sums_complete_products_per_group()
    {
        var rows = EnergyConsumptionCalculator.BuildAtmozRows(CreateSampleReport().Products);

        rows.Should().ContainSingle().Which.Should().Be(new AtmozScope311Row(
            "Secon", null, null, null, "Fläktar", "Energiförbrukning", 4000, "kWh", "Uppskattat",
            "5 st sålda, livslängd 10 år"));
    }

    /// <summary>
    /// Tests the BuildAtmozRows method to make sure the comment shows a lifetime range, with Swedish decimals and no trailing zeros.
    /// </summary>
    [Fact]
    public void BuildAtmozRows_comment_shows_lifetime_range()
    {
        var report = EnergyConsumptionCalculator.BuildReport(2025,
        [
            (CreateProduct("Fläkt kort", 50, 10.00m, FansGroup), 4.00m),
            (CreateProduct("Fläkt lång", 50, 12.5m, FansGroup), 1)
        ]);

        EnergyConsumptionCalculator.BuildAtmozRows(report.Products).Single().Comment
            .Should().Be("5 st sålda, livslängd 10–12,5 år");
    }

    /// <summary>
    /// Tests the BuildAtmozRows method to make sure lifetimes that look the same once rounded give one value, never "10–10 år".
    /// </summary>
    [Fact]
    public void BuildAtmozRows_comment_shows_one_lifetime_when_rounded_lifetimes_match()
    {
        var report = EnergyConsumptionCalculator.BuildReport(2025,
        [
            (CreateProduct("Fläkt A", 50, 10.001m, FansGroup), 1),
            (CreateProduct("Fläkt B", 50, 10.004m, FansGroup), 1)
        ]);

        EnergyConsumptionCalculator.BuildAtmozRows(report.Products).Single().Comment
            .Should().Be("2 st sålda, livslängd 10 år");
    }

    /// <summary>
    /// Tests the BuildAtmozRows method to make sure measured and estimated products in the same group become separate rows.
    /// </summary>
    [Fact]
    public void BuildAtmozRows_splits_measured_and_estimated()
    {
        var measured = CreateProduct("Fläkt M", 50, 10, FansGroup);
        measured.MeasurementQuality = "measured";
        var report = EnergyConsumptionCalculator.BuildReport(2025,
            [(measured, 1), (CreateProduct("Fläkt E", 50, 10, FansGroup), 2)]);

        var rows = EnergyConsumptionCalculator.BuildAtmozRows(report.Products);

        rows.Select(row => (row.MeasuredOrEstimated, row.ActivityData))
            .Should().Equal(("Uppmätt", 500m), ("Uppskattat", 1000m));
    }

    /// <summary>
    /// Tests the BuildAtmozRows method to make sure products with no energy use give no row.
    /// </summary>
    [Fact]
    public void BuildAtmozRows_leaves_out_products_without_energy_use()
    {
        var report = EnergyConsumptionCalculator.BuildReport(2025, [(CreateProduct("Passiv del", 0, null, FansGroup), 5)]);

        EnergyConsumptionCalculator.BuildAtmozRows(report.Products).Should().BeEmpty();
    }
}