using FluentAssertions;
using SeconSbtiBackend.Importing.Mobigo;
using SeconSbtiBackend.Importing.Visma;
using Xunit;

namespace tests.ImportingTests.Mobigo;

public class MobigoParserTests
{
    private static ParsedMobigoFile Parse(MobigoFileBuilder builder)
    {
        using var stream = builder.ToStream();
        return MobigoParser.Parse(stream);
    }

    private static MobigoFileBuilder Line(
        decimal quantity = 1m,
        decimal unitPrice = 100m,
        decimal discount = 0m,
        decimal amount = 100m) =>
        new MobigoFileBuilder()
            .Line(
                "10001",
                quantity: quantity,
                unitPrice: unitPrice,
                discount: discount,
                amount: amount);

    /**********************Basic parsing**********************/

    [Fact]
    public void Parse_reads_all_fields_of_a_work_order_line()
    {
        var file = Parse(MobigoFileBuilder.Standard());
        file.Lines.Should().HaveCount(2);
        var line = file.Lines[0];

        line.WorkOrder.Should().Be("10001");
        line.Status.Should().Be("Avslutad");
        line.Customer.Should().Be("Kund AB");
        line.ArticleNumber.Should().Be("700002115");
        line.Name.Should().Be("Material");
        line.DeliveryDate.Should().Be(new DateOnly(2026, 1, 10));
        line.Quantity.Should().Be(2m);
        line.Unit.Should().Be("st");
        line.Invoiced.Should().BeFalse();
        line.UnitPrice.Should().Be(100m);
        line.Discount.Should().Be(0m);
        line.Amount.Should().Be(200m);
        line.RowNumber.Should().Be(MobigoFileBuilder.FirstLineRow);
    }

    [Fact]
    public void Parse_reads_total()
    {
        var file = Parse(MobigoFileBuilder.Standard());
        file.Total.Should().Be(800m);
        file.TotalRowNumber.Should().Be(4);
    }

    [Fact]
    public void Parse_of_a_consistent_file_has_no_issues()
    {
        Parse(MobigoFileBuilder.Standard()).Issues.Should().BeEmpty();
    }

    [Fact]
    public void Parse_reads_multiple_work_order_lines()
    {
        var file = Parse(MobigoFileBuilder.Standard());
        file.Lines.Should().HaveCount(2);
        file.Lines.Select(x => x.WorkOrder).Should().Equal("10001", "10002");
    }

    /**********************Data types and optional fields**********************/
    [Fact]
    public void Parse_reads_article_number_as_text_when_it_is_a_string()
    {
        var file = Parse(new MobigoFileBuilder()
                .Line("10001", articleNumber: "SAS61.03")
                .Total(100m));

        file.Lines.Single().ArticleNumber.Should().Be("SAS61.03");
    }

    [Fact]
    public void Parse_reads_article_number_as_text_when_it_is_a_number()
    {
        var file = Parse(new MobigoFileBuilder()
                .Line("10001", articleNumber: 700002115)
                .Total(100m));

        file.Lines.Single().ArticleNumber.Should().Be("700002115");
    }

    [Fact]
    public void Parse_reads_invoiced_as_true_when_value_is_ja()
    {
        var file = Parse(new MobigoFileBuilder()
                .Line("10001", invoiced: "Ja")
                .Total(100m));

        file.Lines.Single().Invoiced.Should().BeTrue();
    }

    [Theory]
    [InlineData("Nej")]
    [InlineData("ja ")]
    [InlineData("JA")]
    [InlineData(null)]
    public void Parse_only_treats_exact_ja_as_invoiced(string? value)
    {
        var file = Parse(new MobigoFileBuilder()
                .Line("10001", invoiced: value)
                .Total(100m));

        file.Lines.Single().Invoiced.Should().BeFalse();
    }

    [Fact]
    public void Parse_reads_missing_optional_values_as_null()
    {
        var file = Parse(new MobigoFileBuilder()
                .Line(
                    "10001",
                    status: null,
                    customer: null,
                    articleNumber: null,
                    name: null,
                    deliveryDate: null,
                    quantity: null,
                    unit: null,
                    invoiced: null,
                    unitPrice: null,
                    discount: null,
                    amount: null)
                .Total(0m));

        var line = file.Lines.Single();

        line.Status.Should().BeNull();
        line.Customer.Should().BeNull();
        line.ArticleNumber.Should().BeNull();
        line.Name.Should().BeNull();
        line.DeliveryDate.Should().BeNull();
        line.Quantity.Should().BeNull();
        line.Unit.Should().BeNull();
        line.Invoiced.Should().BeFalse();
        line.UnitPrice.Should().BeNull();
        line.Discount.Should().BeNull();
        line.Amount.Should().BeNull();
        file.Issues.Should().BeEmpty();
    }

    /**********************Discount and amount validation**********************/
    [Fact]
    public void Parse_reads_discount_as_fraction()
    {
        var file = Parse(new MobigoFileBuilder()
            .Line("10001",quantity: 2m, unitPrice: 100m,
                discount: 0.10m,
                amount: 220m)
            .Total(220m));

        file.Lines.Should().ContainSingle()
            .Which.Discount.Should().Be(0.10m);

        file.Issues.Should().BeEmpty();
    }

    [Fact]
    public void Parse_accepts_correct_amount_with_discount()
    {
        var file = Parse(
            Line(quantity: 4m, unitPrice: 250m, discount: -0.10m, amount: 900m).Total(900m));

        file.Issues.Should().BeEmpty();
    }

    [Fact]
    public void Parse_reports_amount_mismatch()
    {
        var file = Parse(
            Line(quantity: 2m, unitPrice: 100m, amount: 150m).Total(150m));

        file.Issues.Should().ContainSingle().Which.Should().Be(
                new ParsedMobigoIssue(
                    MobigoFileBuilder.FirstLineRow,
                    ParsedMobigoIssueCodes.AmountMismatch));
    }

    [Fact]
    public void Parse_accepts_amount_difference_within_tolerance()
    {
        var file = Parse(
            Line(quantity: 1m, unitPrice: 100m, amount: 100.01m).Total(100.01m));

        file.Issues.Should().BeEmpty();
    }

    [Fact]
    public void Parse_reports_amount_difference_above_tolerance()
    {
        var file = Parse(
            Line(quantity: 1m, unitPrice: 100m, amount: 100.02m).Total(100.02m));

        file.Issues.Should().ContainSingle()
            .Which.Code.Should().Be(ParsedMobigoIssueCodes.AmountMismatch);
    }

    [Fact]
    public void Parse_rounds_expected_amount_to_two_decimals()
    {
        var file = Parse(
            Line(quantity: 3m, unitPrice: 10.005m, amount: 30.02m).Total(30.02m));

        file.Issues.Should().BeEmpty();
    }

    [Fact]
    public void Parse_does_not_validate_amount_when_required_values_are_missing()
    {
        var file = Parse(
            new MobigoFileBuilder()
                .Line("10001", quantity: null, unitPrice: 100m, amount: 50m).Total(50m));

        file.Issues.Should().BeEmpty();
    }

    /**********************Total validation**********************/
    [Fact]
    public void Parse_reports_total_mismatch()
    {
        var file = Parse(
            Line(amount: 100m).Total(999m));

        file.Issues.Should().ContainSingle().Which.Should().Be(
                new ParsedMobigoIssue(3, ParsedMobigoIssueCodes.TotalMismatch));
    }

    [Fact]
    public void Parse_reports_missing_total()
    {
        var file = Parse(Line());

        file.Issues.Should().ContainSingle().Which.Should().Be(
                new ParsedMobigoIssue(2, ParsedMobigoIssueCodes.TotalMissing));
    }

    [Fact]
    public void Parse_reports_total_mismatch_when_multiple_lines_do_not_match()
    {
        var file = Parse(
            new MobigoFileBuilder()
                .Line("10001", quantity: 1m, unitPrice: 100m, amount: 100m)
                .Line("10002", quantity: 2m, unitPrice: 100m, amount: 200m)
                .Total(250m));

        file.Issues.Should().ContainSingle().Which.Should().Be(
                new ParsedMobigoIssue(4, ParsedMobigoIssueCodes.TotalMismatch));
    }

    [Fact]
    public void Parse_sums_null_amounts_as_zero()
    {
        var file = Parse(new MobigoFileBuilder()
                .Line("10001", amount: null)
                .Line("10002", amount: 100m)
                .Total(100m));

        file.Issues.Should().BeEmpty();
    }

    /**********************Blank rows and total row**********************/

    [Fact]
    public void Parse_skips_blank_rows()
    {
        var file = Parse(new MobigoFileBuilder()
                .Line("10001")
                .BlankRow()
                .Line("10002")
                .Total(200m));

        file.Lines.Should().HaveCount(2);
        file.Issues.Should().BeEmpty();
    }

    [Fact]
    public void Parse_stops_reading_after_total_row()
    {
        var file = Parse(new MobigoFileBuilder()
                .Line("10001")
                .Total(100m)
                .Line("10002"));

        file.Lines.Should().ContainSingle();
        file.Issues.Should().BeEmpty();
    }

    [Fact]
    public void Parse_reads_total_from_cell_after_summa_label()
    {
        var file = Parse(new MobigoFileBuilder()
                .Line("10001")
                .RawRow("SUMMA:", 100m)
                .Total(999m));

        file.Total.Should().Be(100m);
        file.TotalRowNumber.Should().Be(3);
    }

    /**********************Invalid files**********************/
    [Fact]
    public void Parse_throws_when_header_is_missing()
    {
        var builder = new MobigoFileBuilder()
            .WithHeaders("Konto", "Namn", "Datum")
            .RawRow("10001", "Test", "2026-01-01");

        var act = () => Parse(builder);
        act.Should().Throw<VismaFileFormatException>()
            .WithMessage("*Uppdrag*Summa*");
    }

    [Fact]
    public void Parse_throws_when_work_order_column_is_missing()
    {
        var builder = new MobigoFileBuilder()
            .WithHeaders(
                "Task", "Kund", "Nr", "Namn",
                "Leveransdatum", "Antal", "Enhet",
                "Fakturerad", "Á-pris", "", "Summa")
            .RawRow(
                "Avslutad", "Kund AB", "123", "Test",
                null, 1m, "st", "Nej", 100m, 100m);

        var act = () => Parse(builder);
        act.Should().Throw<VismaFileFormatException>()
            .WithMessage("*Uppdrag*Summa*");
    }

    [Fact]
    public void Parse_throws_when_any_required_column_is_missing()
    {
        var requiredColumns = new[]
        {
            "Task",
            "Kund",
            "Nr",
            "Namn",
            "Leveransdatum",
            "Antal",
            "Enhet",
            "Fakturerad",
            "Á-pris"
        };

        foreach (var missing in requiredColumns)
        {
            var headers = MobigoHeaders()
                .Where(header => header != missing).ToArray();

            var builder = new MobigoFileBuilder()
                .WithHeaders(headers)
                .RawRow(
                    "10001", "Avslutad", "Kund AB", "123",
                    "Test", null, 1m, "st", "Nej", 100m, 100m);

            var act = () => Parse(builder);
            act.Should().Throw<VismaFileFormatException>()
                .WithMessage($"Kolumnen '{missing}' saknas i filen.");
        }
    }

    [Fact]
    public void Parse_throws_when_file_contains_no_work_order_lines()
    {
        var builder = new MobigoFileBuilder().Total(0m);
        var act = () => Parse(builder);

        act.Should().Throw<VismaFileFormatException>()
            .WithMessage("Filen innehåller inga uppdragsrader.");
    }

    [Fact]
    public void Parse_throws_when_file_contains_only_blank_rows()
    {
        var builder = new MobigoFileBuilder().BlankRow().BlankRow();
        var act = () => Parse(builder);

        act.Should().Throw<VismaFileFormatException>()
            .WithMessage("Filen innehåller inga uppdragsrader.");
    }

    private static string[] MobigoHeaders() =>
    [
        "Uppdrag",
        "Task",
        "Kund",
        "Nr",
        "Namn",
        "Leveransdatum",
        "Antal",
        "Enhet",
        "Fakturerad",
        "Á-pris",
        "",
        "Summa"
    ];
}
