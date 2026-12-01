using FluentAssertions;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Importing.Mobigo;
using tests.ImportingTests.Mobigo;

namespace tests.ServiceTests.MobigoImportServiceTests;

public sealed class MobigoImportPreviewTests
{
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
    public async Task PreviewAsync_returns_lines_to_import()
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        var result = await service.PreviewAsync(
            MobigoImportTestHelper.CreateValidFileStream(),
            "export.xlsx",
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.Ok);

        var response = result.Response!;

        response.CanImport.Should().BeTrue();
        response.FileName.Should().Be("export.xlsx");
        response.Total.Should().Be(200m);
        response.FileTotal.Should().Be(200m);

        response.ToImport.Lines.Should().Be(1);
        response.ToImport.Rows.Should().Be(1);
        response.ToImport.Quantity.Should().Be(2m);

        response.LinesToImport.Should().ContainSingle();

        var line = response.LinesToImport.Single();

        line.WorkOrder.Should().Be("10001");
        line.ArticleNumber.Should().Be("700002115");
        line.ProductName.Should().Be("Material");
        line.IsNewProduct.Should().BeTrue();
        line.DeliveryDate.Should().Be(new DateOnly(2026, 1, 10));
        line.Quantity.Should().Be(2m);
        line.RowNumbers.Should().Equal(2);

        response.NewProducts.Should().ContainSingle()
            .Which.ArticleNumber.Should().Be("700002115");
    }

    [Fact]
    public async Task PreviewAsync_groups_rows_with_same_work_order_article_and_date()
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        var bytes = new MobigoFileBuilder()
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
            .Line(
                workOrder: "10001",
                status: "Klart",
                articleNumber: "700002115",
                name: "Material",
                deliveryDate: new DateTime(2026, 1, 10),
                quantity: 3m,
                unit: "st",
                unitPrice: 100m,
                amount: 300m)
            .Total(500m)
            .ToBytes();

        var result = await service.PreviewAsync(
            new MemoryStream(bytes),
            "export.xlsx",
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.Ok);

        var response = result.Response!;

        response.CanImport.Should().BeTrue();
        response.LinesToImport.Should().ContainSingle();

        var line = response.LinesToImport.Single();

        line.Quantity.Should().Be(5m);
        line.RowNumbers.Should().Equal(2, 3);

        response.ToImport.Lines.Should().Be(1);
        response.ToImport.Rows.Should().Be(2);
        response.ToImport.Quantity.Should().Be(5m);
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

    [Fact]
    public async Task PreviewAsync_skips_rows_without_article_number()
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        var bytes = new MobigoFileBuilder()
            .Line(
                workOrder: "10001",
                status: "Klart",
                articleNumber: null,
                name: "Material",
                deliveryDate: new DateTime(2026, 1, 10),
                quantity: 2m,
                unit: "st",
                unitPrice: 100m,
                amount: 200m)
            .Total(200m)
            .ToBytes();

        var result = await service.PreviewAsync(
            new MemoryStream(bytes),
            "export.xlsx",
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.Ok);
        result.Response!.CanImport.Should().BeFalse();
        result.Response.SkippedRows.Should().ContainSingle();
        result.Response.Warnings.Should().Contain(MobigoWarnings.RowsSkipped);
    }

    [Fact]
    public async Task PreviewAsync_reports_rows_with_missing_or_invalid_values()
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        var builder = new MobigoFileBuilder()
            .Line(
                workOrder: "",
                status: "Klart",
                articleNumber: "A1",
                name: "Material",
                deliveryDate: new DateTime(2026, 1, 10),
                quantity: 2m,
                unit: "st",
                amount: 200m)
            .Line(
                workOrder: "10002",
                status: "Klart",
                articleNumber: "A2",
                name: "Material",
                deliveryDate: null,
                quantity: 2m,
                unit: "st",
                amount: 200m)
            .Line(
                workOrder: "10003",
                status: "Klart",
                articleNumber: "A3",
                name: "Material",
                deliveryDate: new DateTime(2026, 1, 10),
                quantity: null,
                unit: "st",
                amount: 0m)
            .Line(
                workOrder: "10004",
                status: "Klart",
                articleNumber: "A4",
                name: "Material",
                deliveryDate: new DateTime(2026, 1, 10),
                quantity: -2m,
                unit: "st",
                amount: -200m)
            .Total(200m);

        var result = await service.PreviewAsync(
            new MemoryStream(builder.ToBytes()),
            "export.xlsx",
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.Ok);
        result.Response!.CanImport.Should().BeFalse();
        result.Response.Blockers.Should().Contain(MobigoBlockers.InvalidRows);
        result.Response.Issues.Should().HaveCount(4);
    }
}
