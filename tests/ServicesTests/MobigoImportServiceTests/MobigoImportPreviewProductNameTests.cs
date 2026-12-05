using FluentAssertions;
using SeconSbtiBackend.Importing.Mobigo;

namespace tests.ServicesTests.MobigoImportServiceTests;

public class MobigoImportPreviewExistingProductNameTests{
    [Fact]
    public async Task PreviewAsync_uses_most_frequent_name_for_new_product()
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        var bytes = MobigoImportTestHelper.CreateFileWithNames(
            ("1", "Vattenprov A"),
            ("2", "Vattenprov B"),
            ("3", "Vattenprov B"));

        var result = await service.PreviewAsync(new MemoryStream(bytes), "export.xlsx", CancellationToken.None);

        result.Response!.NewProducts.Should().ContainSingle()
            .Which.Name.Should().Be("Vattenprov B");
    }

    [Fact]
    public async Task PreviewAsync_treats_names_that_differ_only_in_whitespace_as_the_same()
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        var bytes = MobigoImportTestHelper.CreateFileWithNames(
            ("1", "Vattenprov   Legionella"),
            ("2", " Vattenprov Legionella "),
            ("3", "Annat namn"));

        var result = await service.PreviewAsync(new MemoryStream(bytes), "export.xlsx", CancellationToken.None);

        result.Response!.NewProducts.Should().ContainSingle()
            .Which.Name.Should().Be("Vattenprov Legionella");
    }

    [Fact]
    public async Task PreviewAsync_uses_article_number_as_name_when_file_has_no_name()
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        var bytes = MobigoImportTestHelper.CreateFileWithNames(("1", null));

        var result = await service.PreviewAsync(new MemoryStream(bytes), "export.xlsx", CancellationToken.None);

        result.Response!.NewProducts.Should().ContainSingle()
            .Which.Name.Should().Be("A1");
        result.Response.LinesToImport.Single().ProductName.Should().Be("A1");
    }

    [Fact]
    public async Task PreviewAsync_uses_first_name_in_file_when_names_are_equally_frequent()
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        var bytes = MobigoImportTestHelper.CreateFileWithNames(
            ("1", "Vattenprov B"),
            ("2", "Vattenprov A"));

        var result = await service.PreviewAsync(new MemoryStream(bytes), "export.xlsx", CancellationToken.None);

        result.Response!.NewProducts.Should().ContainSingle()
            .Which.Name.Should().Be("Vattenprov B");
    }
}