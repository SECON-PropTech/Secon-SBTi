using System.Text;
using SeconSbtiBackend.Importing.Autoplan;
using tests.ImportingTests.Autoplan;
using Xunit;

namespace tests.ServicesTests;

/// <summary>
/// Tests preview summaries, reconciliation issues and file validation
/// using PDF fixtures created in memory.
/// </summary>
public class AutoplanImportServiceTests
{
    [Fact]
    public async Task Preview_aggregates_statements_vehicles_and_date_ranges()
    {
        // Pages deliberately use a different order than their dates.
        // The same vehicle also appears on two pages with different casing.
        var pdf = new AutoplanPdfBuilder()
            .Page(
                invoiceNumber: "900002",
                registrationNumber: "ABC123",
                periodFrom: "26-02-01",
                periodTo: "26-02-28")
            .Line(date: "260126", liters: "10,25")
            .Total("10,25")
            .Page(
                invoiceNumber: "900003",
                registrationNumber: "XYZ789",
                periodFrom: "26-03-01",
                periodTo: "26-03-31")
            .Line(date: "260203", liters: "20,50")
            .Line(date: "260210", liters: "5,25")
            .Total("25,75")
            .Page(
                invoiceNumber: "900001",
                registrationNumber: "abc123",
                periodFrom: "26-01-01",
                periodTo: "26-01-31")
            .Line(date: "251231", liters: "4,00")
            .Total("4,00")
            .ToBytes();

        var result = await PreviewAsync(pdf);
        var preview = AssertSuccessful(result);

        Assert.Equal("autoplan.pdf", preview.FileName);
        Assert.Equal("autoplan", preview.Source);

        Assert.Equal(new DateOnly(2026, 1, 1), preview.PeriodFrom);
        Assert.Equal(new DateOnly(2026, 3, 31), preview.PeriodTo);

        Assert.Equal(
            new DateOnly(2025, 12, 31),
            preview.FuelingDateFrom);

        Assert.Equal(
            new DateOnly(2026, 2, 10),
            preview.FuelingDateTo);

        Assert.Equal(3, preview.StatementCount);
        Assert.Equal(2, preview.VehicleCount);
        Assert.Equal(4, preview.FuelingCount);

        Assert.Equal(40m, preview.TotalLiters);
        Assert.Equal(40m, preview.StatementTotalLiters);

        Assert.True(preview.IsReconciled);
        Assert.Empty(preview.Issues);
    }

    [Fact]
    public async Task Preview_without_fuelings_returns_zero_and_null_dates()
    {
        // Fee-only statements can contain a quantity of one for leasing,
        // while their summary has no litres column.
        var pdf = new AutoplanPdfBuilder()
            .Page()
            .Line(fuelCode: "LEASING", liters: "1,00")
            .Total("0,00")
            .RemoveText("0,00")
            .ToBytes();

        var result = await PreviewAsync(pdf);
        var preview = AssertSuccessful(result);

        Assert.Equal(1, preview.StatementCount);
        Assert.Equal(1, preview.VehicleCount);
        Assert.Equal(0, preview.FuelingCount);

        Assert.Null(preview.FuelingDateFrom);
        Assert.Null(preview.FuelingDateTo);

        Assert.Equal(0m, preview.TotalLiters);
        Assert.Equal(0m, preview.StatementTotalLiters);

        Assert.Empty(Assert.Single(preview.Statements).Fuelings);
        Assert.True(preview.IsReconciled);
        Assert.Empty(preview.Issues);
    }

    [Fact]
    public async Task Preview_reports_page_mismatches_even_when_totals_match()
    {
        // The differences cancel out across the file.
        // Each page must still produce its own reconciliation issue.
        var pdf = new AutoplanPdfBuilder()
            .Page(registrationNumber: "ABC123")
            .Line(liters: "10,00")
            .Total("11,00")
            .Page(registrationNumber: "XYZ789")
            .Line(liters: "20,00")
            .Total("19,00")
            .ToBytes();

        var result = await PreviewAsync(pdf);
        var preview = AssertSuccessful(result);

        Assert.Equal(30m, preview.TotalLiters);
        Assert.Equal(30m, preview.StatementTotalLiters);
        Assert.False(preview.IsReconciled);

        Assert.Equal(
            new[] { 1, 2 },
            preview.Issues.Select(issue => issue.PageNumber));

        Assert.All(preview.Issues, issue =>
        {
            Assert.Equal(
                AutoplanPreviewIssueCodes.TotalMismatch,
                issue.Code);

            Assert.False(string.IsNullOrWhiteSpace(issue.Message));
        });
    }

    [Fact]
    public async Task Preview_accepts_difference_within_reconciliation_tolerance()
    {
        var pdf = new AutoplanPdfBuilder()
            .Page()
            .Line(liters: "10,00")
            .Total("10,01")
            .ToBytes();

        var result = await PreviewAsync(pdf);
        var preview = AssertSuccessful(result);

        Assert.Equal(10m, preview.TotalLiters);
        Assert.Equal(10.01m, preview.StatementTotalLiters);
        Assert.True(preview.IsReconciled);
        Assert.Empty(preview.Issues);
    }

    [Theory]
    [InlineData("autoplan.pdf", "autoplan.pdf")]
    [InlineData("AUTOPLAN.PDF", "AUTOPLAN.PDF")]
    [InlineData("folder/autoplan.pdf", "autoplan.pdf")]
    [InlineData(@"folder\autoplan.pdf", "autoplan.pdf")]
    [InlineData(@"C:\fakepath\autoplan.pdf", "autoplan.pdf")]
    public async Task Preview_accepts_pdf_and_removes_client_directory(
        string fileName,
        string expectedFileName)
    {
        var result = await PreviewAsync(
            AutoplanPdfBuilder.Standard().ToBytes(),
            fileName);

        var preview = AssertSuccessful(result);

        Assert.Equal(expectedFileName, preview.FileName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public async Task Preview_rejects_missing_file_name(string fileName)
    {
        var result = await PreviewAsync(
            AutoplanPdfBuilder.Standard().ToBytes(),
            fileName);

        AssertInvalid(result, "Filen saknar filnamn.");
    }

    [Theory]
    [InlineData("autoplan.txt")]
    [InlineData("autoplan.xlsx")]
    [InlineData("autoplan")]
    [InlineData("autoplan.pdf.exe")]
    public async Task Preview_rejects_unsupported_extension(string fileName)
    {
        var result = await PreviewAsync(
            AutoplanPdfBuilder.Standard().ToBytes(),
            fileName);

        AssertInvalid(result, "Endast PDF-filer stöds.");
    }

    [Fact]
    public async Task Preview_rejects_empty_file()
    {
        var result = await PreviewAsync(Array.Empty<byte>());

        AssertInvalid(result, "Filen är tom.");
    }

    [Fact]
    public async Task Preview_rejects_file_larger_than_ten_megabytes()
    {
        var bytes = new byte[
            (int)AutoplanImportService.MaxFileSize + 1];

        var result = await PreviewAsync(bytes);

        AssertInvalid(result, "Filen är större än 10 MB.");
    }

    [Fact]
    public async Task Preview_converts_invalid_pdf_to_file_error()
    {
        var result = await PreviewAsync(
            Encoding.ASCII.GetBytes("This is not a PDF."));

        AssertInvalid(
            result,
            "Filen kunde inte läsas som en PDF.");
    }

    [Fact]
    public async Task Preview_rejects_pdf_without_readable_text()
    {
        var pdf = new AutoplanPdfBuilder()
            .EmptyPage()
            .ToBytes();

        var result = await PreviewAsync(pdf);

        AssertInvalid(
            result,
            "PDF-filen saknar läsbar text. " +
            "Använd en textbaserad PDF från Autoplan.");
    }

    [Fact]
    public async Task Preview_rejects_pdf_from_another_supplier()
    {
        var pdf = AutoplanPdfBuilder.Standard()
            .ReplaceText(
                "SE663000013801",
                "SE123456789001")
            .ToBytes();

        var result = await PreviewAsync(pdf);

        AssertInvalid(
            result,
            "Filen känns inte igen som en förarredovisning från Autoplan.");
    }

    [Fact]
    public async Task Preview_propagates_cancellation()
    {
        var service = new AutoplanImportService();

        using var content = new MemoryStream(
            AutoplanPdfBuilder.Standard().ToBytes());

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.PreviewAsync(
                content,
                "autoplan.pdf",
                cancellation.Token));
    }

    private static async Task<AutoplanImportResult> PreviewAsync(
        byte[] bytes,
        string fileName = "autoplan.pdf")
    {
        var service = new AutoplanImportService();
        using var content = new MemoryStream(bytes, writable: false);

        return await service.PreviewAsync(
            content,
            fileName,
            CancellationToken.None);
    }

    private static AutoplanImportResponse AssertSuccessful(
        AutoplanImportResult result)
    {
        Assert.Equal(AutoplanImportStatus.Ok, result.Status);
        Assert.Null(result.Message);

        return Assert.IsType<AutoplanImportResponse>(result.Response);
    }

    private static void AssertInvalid(
        AutoplanImportResult result,
        string expectedMessage)
    {
        Assert.Equal(AutoplanImportStatus.InvalidFile, result.Status);
        Assert.Null(result.Response);
        Assert.Equal(expectedMessage, result.Message);
    }
}