using System.Globalization;
using System.Text;
using SeconSbtiBackend.Importing.Autoplan;
using Xunit;

namespace tests.ImportingTests.Autoplan;

public class AutoplanStatementParserTests
{
    [Fact]
    public void Parse_reads_statement_fields_and_source_position()
    {
        var statement = Parse(AutoplanPdfBuilder.Standard());

        Assert.Equal(1, statement.PageNumber);
        Assert.Equal("900001", statement.InvoiceNumber);
        Assert.Equal(new DateOnly(2026, 1, 1), statement.PeriodFrom);
        Assert.Equal(new DateOnly(2026, 1, 31), statement.PeriodTo);
        Assert.Equal("ABC123", statement.RegistrationNumber);
        Assert.Equal("Volvo V60", statement.Model);
        Assert.Equal(45.12m, statement.TotalLiters);
        Assert.Equal(45.12m, statement.ParsedLiters);
        Assert.True(statement.IsReconciled);

        var fueling = Assert.Single(statement.Fuelings);

        Assert.Equal(
            new ParsedAutoplanFueling(
                RowNumber: AutoplanPdfBuilder.FirstFuelingRowNumber,
                Date: new DateOnly(2026, 1, 10),
                RegistrationNumber: "ABC123",
                Station: "PREEM STOCKHOLM",
                FuelCode: "DIESEL 7% RME",
                Liters: 45.12m),
            fueling);
    }

    [Fact]
    public void Parse_reads_multiple_vehicles_from_separate_pages()
    {
        var pdf = new AutoplanPdfBuilder()
            .Page(
                invoiceNumber: "900001",
                registrationNumber: "ABC123")
            .Line(liters: "45,12")
            .Total("45,12")
            .Page(
                invoiceNumber: "900001",
                registrationNumber: "XYZ789",
                model: "Ford Transit")
            .Line(
                date: "260111",
                fuelCode: "BENSIN 95 OKTAN",
                liters: "60,00")
            .Total("60,00")
            .ToBytes();

        var statements = AutoplanStatementParser.Parse(pdf);

        Assert.Collection(
            statements,
            first =>
            {
                Assert.Equal(1, first.PageNumber);
                Assert.Equal("900001", first.InvoiceNumber);
                Assert.Equal("ABC123", first.RegistrationNumber);
                Assert.Equal(45.12m, first.ParsedLiters);
                Assert.True(first.IsReconciled);

                Assert.Equal(
                    "ABC123",
                    Assert.Single(first.Fuelings).RegistrationNumber);
            },
            second =>
            {
                Assert.Equal(2, second.PageNumber);
                Assert.Equal("900001", second.InvoiceNumber);
                Assert.Equal("XYZ789", second.RegistrationNumber);
                Assert.Equal("Ford Transit", second.Model);
                Assert.Equal(60m, second.ParsedLiters);
                Assert.True(second.IsReconciled);

                var fueling = Assert.Single(second.Fuelings);

                Assert.Equal("XYZ789", fueling.RegistrationNumber);
                Assert.Equal(new DateOnly(2026, 1, 11), fueling.Date);
                Assert.Equal("BENSIN 95 OKTAN", fueling.FuelCode);
            });
    }

    [Fact]
    public void Parse_uses_coordinates_instead_of_pdf_content_order()
    {
        var statement = Parse(
            AutoplanPdfBuilder.Standard()
                .ReverseContentOrder());

        var fueling = Assert.Single(statement.Fuelings);

        Assert.Equal("900001", statement.InvoiceNumber);
        Assert.Equal(
            AutoplanPdfBuilder.FirstFuelingRowNumber,
            fueling.RowNumber);
        Assert.Equal("PREEM STOCKHOLM", fueling.Station);
        Assert.Equal("DIESEL 7% RME", fueling.FuelCode);
        Assert.Equal(45.12m, fueling.Liters);
        Assert.True(statement.IsReconciled);
    }

    [Theory]
    [InlineData("1.484,41", "1484.41")]
    [InlineData("1484,41", "1484.41")]
    [InlineData("1.484,41-", "-1484.41")]
    [InlineData("1484,41-", "-1484.41")]
    [InlineData("0,00", "0")]
    public void Parse_reads_swedish_quantities_and_trailing_minus(
        string quantity,
        string expectedValue)
    {
        var statement = Parse(
            new AutoplanPdfBuilder()
                .Page()
                .Line(liters: quantity)
                .Total(quantity));

        var expected = decimal.Parse(
            expectedValue,
            CultureInfo.InvariantCulture);

        Assert.Equal(
            expected,
            Assert.Single(statement.Fuelings).Liters);

        Assert.Equal(expected, statement.TotalLiters);
        Assert.Equal(expected, statement.ParsedLiters);
        Assert.True(statement.IsReconciled);
    }

    [Theory]
    [InlineData("DIESEL")]
    [InlineData("BIODIESEL")]
    [InlineData("BENSIN 95 OKTAN")]
    [InlineData("diesel")]
    public void Parse_preserves_supported_fuel_codes(string fuelCode)
    {
        var statement = Parse(
            new AutoplanPdfBuilder()
                .Page()
                .Line(fuelCode: fuelCode)
                .Total("45,12"));

        Assert.Equal(
            fuelCode,
            Assert.Single(statement.Fuelings).FuelCode);

        Assert.True(statement.IsReconciled);
    }

    [Fact]
    public void Parse_ignores_fees_and_corrections_without_litres()
    {
        var statement = Parse(
            new AutoplanPdfBuilder()
                .Page()
                .Line(fuelCode: "LEASING", liters: null)
                .Line(fuelCode: "FÖRSÄKRING", liters: null)
                .Line(fuelCode: "BENSIN Motbokn.", liters: null)
                .Line()
                .Total("45,12"));

        var fueling = Assert.Single(statement.Fuelings);

        Assert.Equal(
            AutoplanPdfBuilder.FirstFuelingRowNumber + 3,
            fueling.RowNumber);

        Assert.Equal("DIESEL 7% RME", fueling.FuelCode);
        Assert.Equal(45.12m, fueling.Liters);
        Assert.True(statement.IsReconciled);
    }

    [Fact]
    public void Parse_preserves_fueling_date_before_statement_period()
    {
        var statement = Parse(
            new AutoplanPdfBuilder()
                .Page(
                    periodFrom: "26-01-01",
                    periodTo: "26-01-31")
                .Line(date: "251231")
                .Total("45,12"));

        Assert.Equal(new DateOnly(2026, 1, 1), statement.PeriodFrom);

        Assert.Equal(
            new DateOnly(2025, 12, 31),
            Assert.Single(statement.Fuelings).Date);
    }

    [Theory]
    [InlineData("45,12", true)]
    [InlineData("45,13", true)]
    [InlineData("45,14", false)]
    public void Parse_checks_total_with_one_hundredth_tolerance(
        string total,
        bool expectedReconciled)
    {
        var statement = Parse(
            new AutoplanPdfBuilder()
                .Page()
                .Line(liters: "45,12")
                .Total(total));

        Assert.Equal(45.12m, statement.ParsedLiters);
        Assert.Equal(expectedReconciled, statement.IsReconciled);
    }

    [Fact]
    public void Parse_does_not_mark_unrecognized_fuel_as_reconciled()
    {
        var statement = Parse(
            new AutoplanPdfBuilder()
                .Page()
                .Line(fuelCode: "HVO100", liters: "45,12")
                .Total("45,12"));

        Assert.Empty(statement.Fuelings);
        Assert.Equal(45.12m, statement.TotalLiters);
        Assert.Equal(0m, statement.ParsedLiters);
        Assert.False(statement.IsReconciled);
    }

    [Theory]
    [InlineData("Kostnadskod", "Kostnadskod")]
    [InlineData("Leverantör", "Leverantör")]
    [InlineData("Driftskostnader", "Driftskostnader")]
    [InlineData(
        "Fakturanummer : 900001",
        "Fakturanummer")]
    [InlineData(
        "För period : 26-01-01 - 26-01-31",
        "För period")]
    [InlineData(
        "Objektid : ABC123",
        "Objektid")]
    [InlineData(
        "Fabrikat : Volvo V60 Årsmodell : 2023",
        "Fabrikat")]
    public void Parse_rejects_missing_required_fields(
        string removedText,
        string expectedField)
    {
        var builder = AutoplanPdfBuilder.Standard()
            .RemoveText(removedText);

        var exception = Assert.Throws<AutoplanFileFormatException>(
            () => Parse(builder));

        Assert.StartsWith("Sida 1:", exception.Message);
        Assert.Contains(expectedField, exception.Message);
    }

    [Theory]
    [InlineData("260230")]
    [InlineData("261332")]
    public void Parse_rejects_invalid_fueling_dates(string date)
    {
        var builder = new AutoplanPdfBuilder()
            .Page()
            .Line(date: date)
            .Total("45,12");

        var exception = Assert.Throws<AutoplanFileFormatException>(
            () => Parse(builder));

        Assert.Contains("datum", exception.Message);
    }

    [Fact]
    public void Parse_rejects_reversed_statement_period()
    {
        var builder = new AutoplanPdfBuilder()
            .Page(
                periodFrom: "26-02-01",
                periodTo: "26-01-31")
            .Line()
            .Total("45,12");

        var exception = Assert.Throws<AutoplanFileFormatException>(
            () => Parse(builder));

        Assert.Contains("slutdatum", exception.Message);
    }

    [Fact]
    public void Parse_rejects_pdf_from_another_supplier()
    {
        var builder = AutoplanPdfBuilder.Standard()
            .ReplaceText(
                "SE663000013801",
                "SE123456789001");

        var exception = Assert.Throws<AutoplanFileFormatException>(
            () => Parse(builder));

        Assert.Contains("Autoplan", exception.Message);
    }

    [Fact]
    public void Parse_rejects_empty_file()
    {
        var exception = Assert.Throws<AutoplanFileFormatException>(
            () => AutoplanStatementParser.Parse(Array.Empty<byte>()));

        Assert.Contains("tom", exception.Message);
    }

    [Fact]
    public void Parse_rejects_pdf_without_readable_text()
    {
        var pdf = new AutoplanPdfBuilder()
            .EmptyPage()
            .ToBytes();

        var exception = Assert.Throws<AutoplanScannedPdfException>(
            () => AutoplanStatementParser.Parse(pdf));

        Assert.Contains("läsbar text", exception.Message);
    }

    [Fact]
    public void Parse_rejects_non_pdf_bytes()
    {
        var bytes = Encoding.ASCII.GetBytes("This is not a PDF.");

        Assert.Throws<AutoplanFileFormatException>(
            () => AutoplanStatementParser.Parse(bytes));
    }

    [Fact]
    public void Parse_rejects_null_input()
    {
        Assert.Throws<ArgumentNullException>(
            () => AutoplanStatementParser.Parse(null!));
    }

    private static ParsedAutoplanStatement Parse(
        AutoplanPdfBuilder builder)
    {
        return Assert.Single(
            AutoplanStatementParser.Parse(builder.ToBytes()));
    }
}