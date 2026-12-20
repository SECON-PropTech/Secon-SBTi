using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Models;
using tests.IntegrationTests.PostgresTests.Infrastructure;

namespace tests.IntegrationTests.Scope311_SoldProducts;

/// <summary>
/// Runs the Scope 3.11 Atmoz export against Postgres, since the in-memory database does not show
/// whether its queries translate to SQL.
/// </summary>
[Collection("db")]
public class AtmozExportPostgresTests(PostgresFixture fixture) : DbTestBase(fixture)
{
    [Fact]
    public async Task Export_marks_estimated_quantities_and_lists_only_relevant_incomplete_products()
    {
        var connectionString = await Fixture.CreateDatabaseAsync();
        await PostgresFixture.ApplyMigrationsAsync(connectionString);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connectionString).Options;

        await using (var seed = new ApplicationDbContext(options))
        {
            var group = new ProductGroup { Id = Guid.NewGuid(), Name = "Fläktar" };
            var countedFan = Product("Fläkt räknad", 50, group);
            var guessedFan = Product("Fläkt gissad", 50, group);
            var withoutGroup = Product("Pump utan grupp", 50, null);
            var passive = Product("Passiv del", 0, null);
            seed.AddRange(group, countedFan, guessedFan, withoutGroup, passive);
            seed.AddRange(
                Line(countedFan, 2, new DateOnly(2031, 1, 1), "measured"),
                Line(countedFan, 0, new DateOnly(2031, 6, 1), "estimated"),    // zero quantity, does not count
                Line(countedFan, 5, new DateOnly(2032, 1, 1), "estimated"),    // next year, does not count
                Line(guessedFan, 1, new DateOnly(2031, 12, 31), "estimated"),
                Line(withoutGroup, 1, new DateOnly(2031, 6, 1), "measured"),
                Line(passive, 1, new DateOnly(2031, 6, 1), "measured"));
            await seed.SaveChangesAsync();
        }

        await using var dbContext = new ApplicationDbContext(options);
        var export = await new EnergyConsumptionController(dbContext).GetAtmozExport(2031);

        Assert.Equal(
            [("Uppmätt", 1000m, "2 st sålda, livslängd 10 år"), ("Uppskattat", 500m, "1 st sålda, livslängd 10 år")],
            export.Rows.Select(row => (row.MeasuredOrEstimated, row.ActivityData, row.Comment)));
        Assert.Equal(["Pump utan grupp"], export.IncompleteProducts.Select(product => product.Name));
    }

    private static SoldProduct Product(string name, decimal kwhPerYear, ProductGroup? group) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        KwhPerYear = kwhPerYear,
        LifetimeYears = 10,
        GroupId = group?.Id,
        MeasurementQuality = "measured"
    };

    private static MobigoMaterialLine Line(SoldProduct product, decimal quantity, DateOnly date, string quality) => new()
    {
        Id = Guid.NewGuid(),
        ProductId = product.Id,
        Quantity = quantity,
        Date = date,
        MeasurementQuality = quality
    };
}
