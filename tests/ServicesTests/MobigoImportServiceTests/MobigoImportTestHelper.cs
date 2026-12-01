using SeconSbtiBackend.Data;
using SeconSbtiBackend.Models;
using tests.ImportingTests.Mobigo;

namespace tests.ServiceTests.MobigoImportServiceTests;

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
}
