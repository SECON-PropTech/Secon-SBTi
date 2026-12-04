using FluentAssertions;
using SeconSbtiBackend.Importing.Mobigo;

namespace tests.ServicesTests.MobigoImportServiceTests;

public class MobigoImportPreviewExistingDataTests {
    [Fact]
    public async Task PreviewAsync_marks_line_as_already_imported_when_saved_quantity_matches()
    {
        await using var context = TestDatabase.Create();
        var product = await MobigoImportTestHelper.SeedProductAsync(context);
        await MobigoImportTestHelper.SeedSavedLineAsync(context, product, quantity: 2m);
        var service = new MobigoImportService(context);

        var result = await service.PreviewAsync(
            MobigoImportTestHelper.CreateValidFileStream(),
            "export.xlsx",
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.Ok);
        var response = result.Response!;

        response.AlreadyImported.Lines.Should().Be(1);
        response.AlreadyImported.Rows.Should().Be(1);
        response.AlreadyImported.Quantity.Should().Be(2m);
        response.ToImport.Lines.Should().Be(0);
        response.LinesToImport.Should().BeEmpty();
        response.ChangedLines.Should().BeEmpty();
        response.Warnings.Should().NotContain(MobigoWarnings.ChangedSinceImport);
        response.Blockers.Should().Contain(MobigoBlockers.NothingToImport);
        response.CanImport.Should().BeFalse();
    }

    [Fact]
    public async Task PreviewAsync_sums_several_saved_lines_with_same_work_order_product_and_date()
    {
        await using var context = TestDatabase.Create();
        var product = await MobigoImportTestHelper.SeedProductAsync(context);
        await MobigoImportTestHelper.SeedSavedLineAsync(context, product, quantity: 1m);
        await MobigoImportTestHelper.SeedSavedLineAsync(context, product, quantity: 1m);
        var service = new MobigoImportService(context);

        var result = await service.PreviewAsync(
            MobigoImportTestHelper.CreateValidFileStream(),
            "export.xlsx",
            CancellationToken.None);

        result.Response!.AlreadyImported.Lines.Should().Be(1);
        result.Response.ChangedLines.Should().BeEmpty();
    }

    [Fact]
    public async Task PreviewAsync_reports_changed_line_when_saved_quantity_differs()
    {
        await using var context = TestDatabase.Create();
        var product = await MobigoImportTestHelper.SeedProductAsync(context, name: "Befintlig produkt");
        await MobigoImportTestHelper.SeedSavedLineAsync(context, product, quantity: 5m);
        var service = new MobigoImportService(context);

        var result = await service.PreviewAsync(
            MobigoImportTestHelper.CreateValidFileStream(),
            "export.xlsx",
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.Ok);
        var response = result.Response!;

        response.Warnings.Should().Contain(MobigoWarnings.ChangedSinceImport);
        response.AlreadyImported.Lines.Should().Be(0);
        response.LinesToImport.Should().BeEmpty();

        var changed = response.ChangedLines.Should().ContainSingle().Subject;
        changed.WorkOrder.Should().Be("10001");
        changed.ArticleNumber.Should().Be("700002115");
        changed.ProductName.Should().Be("Befintlig produkt");
        changed.DeliveryDate.Should().Be(new DateOnly(2026, 1, 10));
        changed.Quantity.Should().Be(2m);
        changed.ImportedQuantity.Should().Be(5m);
        changed.RowNumbers.Should().Equal(2);
    }

    [Fact]
    public async Task PreviewAsync_does_not_treat_other_date_as_already_imported()
    {
        await using var context = TestDatabase.Create();
        var product = await MobigoImportTestHelper.SeedProductAsync(context);
        await MobigoImportTestHelper.SeedSavedLineAsync(context, product, quantity: 2m, date: new DateOnly(2026, 1, 11));
        var service = new MobigoImportService(context);

        var result = await service.PreviewAsync(
            MobigoImportTestHelper.CreateValidFileStream(),
            "export.xlsx",
            CancellationToken.None);

        var response = result.Response!;
        response.LinesToImport.Should().ContainSingle();
        response.AlreadyImported.Lines.Should().Be(0);
        response.ChangedLines.Should().BeEmpty();
    }

    [Fact]
    public async Task PreviewAsync_uses_name_of_existing_product_and_does_not_mark_it_as_new()
    {
        await using var context = TestDatabase.Create();
        await MobigoImportTestHelper.SeedProductAsync(context, name: "Befintlig produkt");
        var service = new MobigoImportService(context);

        var result = await service.PreviewAsync(
            MobigoImportTestHelper.CreateValidFileStream(), // filen har namnet "Material"
            "export.xlsx",
            CancellationToken.None);

        var response = result.Response!;
        response.CanImport.Should().BeTrue();
        response.NewProducts.Should().BeEmpty();

        var line = response.LinesToImport.Should().ContainSingle().Subject;
        line.ProductName.Should().Be("Befintlig produkt");
        line.IsNewProduct.Should().BeFalse();
    }
}

