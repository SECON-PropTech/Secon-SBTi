using SeconSbtiBackend.Importing.Mobigo;
using FluentAssertions;
using tests.ImportingTests.Mobigo;

namespace tests.ServicesTests.MobigoImportServiceTests;

public class MobigoImportPreviewLineTests {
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

    [Fact]
    public async Task PreviewAsync_blocks_import_when_row_amounts_do_not_match_file_total()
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
            .Total(100m) // matchar inte radernas summa (200)
            .ToBytes();

        var result = await service.PreviewAsync(new MemoryStream(bytes), "export.xlsx", CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.Ok);
        var response = result.Response!;

        response.CanImport.Should().BeFalse();
        response.Blockers.Should().Contain(MobigoBlockers.ReconciliationFailed);
        response.Issues.Should().NotBeEmpty();
        response.Total.Should().Be(200m);
        response.FileTotal.Should().Be(100m);
    }
}
