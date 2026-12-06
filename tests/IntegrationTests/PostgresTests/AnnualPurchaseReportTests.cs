using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;
using tests.IntegrationTests.PostgresTests.Infrastructure;

namespace tests.IntegrationTests.PostgresTests;

public class AnnualPurchaseReportTests(PostgresFixture fixture) : DbTestBase(fixture)
{
    [Fact]
    public async Task Annual_report_matches_detail_queries_at_year_boundaries_and_keeps_units_separate()
    {
        var connectionString = await Fixture.CreateDatabaseAsync();
        await PostgresFixture.ApplyMigrationsAsync(connectionString);
        await using var db = CreateContext(connectionString);
        var supplier = new Supplier { Id = Guid.NewGuid(), Name = "Annual supplier" };
        var user = new AppUser
        {
            Id = Guid.NewGuid(), FirstName = "Annual", LastName = "Tester", Email = "annual@test.se"
        };
        db.Suppliers.Add(supplier);
        db.AppUsers.Add(user);
        AddGood(db, supplier, user, new(2023, 12, 31), 900, "sek");
        AddGood(db, supplier, user, new(2024, 1, 1), 100.25m, "sek");
        AddGood(db, supplier, user, new(2024, 2, 29), 20, "st");
        AddGood(db, supplier, user, new(2024, 12, 31), -10.25m, "sek");
        AddGood(db, supplier, user, new(2024, 12, 31), 3, "st");
        AddGood(db, supplier, user, new(2024, 6, 1), 0, "kg");
        AddGood(db, supplier, user, new(2025, 1, 1), 800, "st");
        AddServices(db, new(2024, 1, 1), new(2024, 12, 31), 40, 60);
        AddServices(db, new(2024, 2, 29), new(2024, 2, 29), 0);
        AddServices(db, new(2023, 12, 31), new(2024, 1, 1), 700);
        AddServices(db, new(2024, 12, 31), new(2025, 1, 1), 600);
        AddServices(db, new(2025, 1, 1), new(2025, 12, 31), 500);
        await db.SaveChangesAsync();

        var goodsService = new PurchasedGoodsService(db);
        var servicesService = new PurchasedServicesService(db);
        var report = await new AnnualPurchaseReportService(goodsService, servicesService)
            .GetAsync(2024, CancellationToken.None);

        report.Year.Should().Be(2024);
        report.PeriodFrom.Should().Be(new DateOnly(2024, 1, 1));
        report.PeriodTo.Should().Be(new DateOnly(2024, 12, 31));
        report.Goods.Should().BeEquivalentTo(new[]
        {
            new AnnualPurchaseTotal("sek", 90m, 2),
            new AnnualPurchaseTotal("st", 23m, 2),
            new AnnualPurchaseTotal("kg", 0m, 1)
        });
        report.Services.Should().Be(new AnnualPurchaseTotal("sek", 100m, 3));

        var goods = (await goodsService.GetAllAsync(2024, null, CancellationToken.None)).Value!;
        var services = await servicesService.GetAllAsync(new() { Year = 2024 }, CancellationToken.None);
        foreach (var total in report.Goods)
        {
            total.Value.Should().Be(goods.Where(g => g.Unit == total.Unit).Sum(g => g.Value));
            total.Count.Should().Be(goods.Count(g => g.Unit == total.Unit));
        }
        report.Services.Value.Should().Be(services.Sum(s => s.Value));
        report.Services.Count.Should().Be(services.Count);
    }

    [Fact]
    public async Task Empty_year_has_no_goods_and_zero_services_without_inventing_records()
    {
        await using var db = TestDatabase.Create();
        var report = await new AnnualPurchaseReportService(
            new PurchasedGoodsService(db), new PurchasedServicesService(db))
            .GetAsync(9999, CancellationToken.None);

        report.PeriodTo.Should().Be(new DateOnly(9999, 12, 31));
        report.Goods.Should().BeEmpty();
        report.Services.Should().Be(new AnnualPurchaseTotal("sek", 0, 0));
    }

    private static ApplicationDbContext CreateContext(string connectionString) =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connectionString).Options);

    private static void AddGood(ApplicationDbContext db, Supplier supplier, AppUser user,
        DateOnly date, decimal value, string unit) => db.PurchasedGoods.Add(new()
        {
            Id = Guid.NewGuid(), Supplier = supplier, CreatedByNavigation = user,
            TransactionDate = date, Value = value, Unit = unit,
            MeasurementQuality = "measured", CreatedAt = DateTime.UtcNow
        });

    private static void AddServices(ApplicationDbContext db, DateOnly from, DateOnly to,
        params decimal[] amounts)
    {
        var report = new ServiceSpendReport { Id = Guid.NewGuid(), PeriodFrom = from, PeriodTo = to };
        for (var index = 0; index < amounts.Length; index++)
            db.PurchasedServices.Add(new()
            {
                Report = report, AccountNo = (5000 + index).ToString(),
                AmountSek = amounts[index], MeasurementQuality = "measured"
            });
    }
}
