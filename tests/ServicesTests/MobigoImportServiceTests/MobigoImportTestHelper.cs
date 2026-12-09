using SeconSbtiBackend.Data;
using SeconSbtiBackend.Models;
using tests.ImportingTests.Mobigo;

namespace tests.ServicesTests.MobigoImportServiceTests;

internal static class MobigoImportTestHelper
{
    public static byte[] CreateValidFile() =>
        new MobigoFileBuilder()
            .Line(
                workOrder: "10001",
                status: "Klart",
                articleNumber: "700002115",
                name: "Material",
                deliveryDate: new DateTime(2026, 1, 10),
                quantity: 2m,
                unit: "st",
                unitPrice: 100m,
                amount: 200m)
            .Total(200m)
            .ToBytes();

    public static MemoryStream CreateValidFileStream() =>
        new(CreateValidFile());

    public static async Task<AppUser> CreateUserAsync(
        ApplicationDbContext context)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "User",
            CreatedAt = DateTime.UtcNow
        };

        context.Add(user);
        await context.SaveChangesAsync();

        return user;
    }

    public static byte[] CreateFile(params Action<MobigoFileBuilder>[] configure)
    {
        var builder = new MobigoFileBuilder();

        foreach (var action in configure)
        {
            action(builder);
        }

        return builder.ToBytes();
    }

    public static async Task<SoldProduct> SeedProductAsync(
        ApplicationDbContext context,
        string articleNo = "700002115",
        string name = "Befintlig produkt")
    {
        var product = new SoldProduct
        {
            Id = Guid.NewGuid(),
            ArticleNo = articleNo,
            Name = name,
            MeasurementQuality = "estimated"
        };

        context.SoldProducts.Add(product);
        await context.SaveChangesAsync();

        return product;
    }

    public static async Task SeedSavedLineAsync(
        ApplicationDbContext context,
        SoldProduct product,
        decimal quantity,
        string workOrder = "10001",
        DateOnly? date = null)
        {
            context.MobigoMaterialLines.Add(new MobigoMaterialLine
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                MobigoWorkOrderId = workOrder,
                Quantity = quantity,
                Date = date ?? new DateOnly(2026, 1, 10),
                MeasurementQuality = "measured"
            });

            await context.SaveChangesAsync();
        }

    public static byte[] CreateFileWithNames(params (string WorkOrder, string? Name)[] rows)
    {
        var builder = new MobigoFileBuilder();

        foreach (var (workOrder, name) in rows)
        {
            builder.Line(
                workOrder: workOrder,
                status: "Klart",
                articleNumber: "A1",
                name: name,
                deliveryDate: new DateTime(2026, 1, 10),
                quantity: 1m,
                unit: "st",
                unitPrice: 100m,
                amount: 100m);
        }

        return builder.Total(rows.Length * 100m).ToBytes();
    }
}
