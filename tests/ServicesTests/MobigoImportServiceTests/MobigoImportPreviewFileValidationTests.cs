using SeconSbtiBackend.Importing.Mobigo;
using FluentAssertions;

namespace tests.ServicesTests.MobigoImportServiceTests;

public class MobigoImportPreviewFileValidationTests{

[Theory]
    [InlineData("export.csv")]
    [InlineData("export.pdf")]
    [InlineData("export")]
    public async Task PreviewAsync_returns_invalid_file_for_unsupported_extension(
        string fileName)
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        var result = await service.PreviewAsync(
            new MemoryStream([1, 2, 3]),
            fileName,
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.InvalidFile);
        result.Message.Should().Be("Endast .xlsx- och .xls-filer stöds.");
    }

    [Fact]
    public async Task ImportAsync_returns_invalid_file_for_unsupported_extension()
    {
        await using var context = TestDatabase.Create();
        var user = await MobigoImportTestHelper.CreateUserAsync(context);
        var service = new MobigoImportService(context);

        var result = await service.ImportAsync(
            new MemoryStream([1, 2, 3]),
            "export.csv",
            user.Id,
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.InvalidFile);
        result.Message.Should().Be("Endast .xlsx- och .xls-filer stöds.");

        context.ImportBatches.Should().BeEmpty();
        context.SoldProducts.Should().BeEmpty();
        context.MobigoMaterialLines.Should().BeEmpty();
    }

    [Fact]
    public async Task PreviewAsync_returns_invalid_file_for_empty_file()
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        var result = await service.PreviewAsync(
            new MemoryStream(),
            "export.xlsx",
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.InvalidFile);
        result.Message.Should().Be("Filen är tom.");
    }

    [Fact]
    public async Task PreviewAsync_returns_invalid_file_when_file_is_too_large()
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        var content = new MemoryStream(
            new byte[MobigoImportService.MaxFileSize + 1]);

        var result = await service.PreviewAsync(
            content,
            "export.xlsx",
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.InvalidFile);
        result.Message.Should().Be("Filen är större än 10 MB.");
    }

    [Fact]
    public async Task PreviewAsync_does_not_create_database_records()
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        await service.PreviewAsync(
            MobigoImportTestHelper.CreateValidFileStream(),
            "export.xlsx",
            CancellationToken.None);

        context.ImportBatches.Should().BeEmpty();
        context.ImportBatchFiles.Should().BeEmpty();
        context.SoldProducts.Should().BeEmpty();
        context.MobigoMaterialLines.Should().BeEmpty();
    }
}