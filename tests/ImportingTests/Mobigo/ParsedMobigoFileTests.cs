
using FluentAssertions;
using SeconSbtiBackend.Importing.Mobigo;
using Xunit;

namespace tests.ImportingTests.Mobigo;

public class ParsedMobigoFileTests
{
    [Fact]
    public void Constructor_initializes_empty_collections_and_null_total()
    {
        var file = new ParsedMobigoFile();

        file.Lines.Should().BeEmpty();
        file.Issues.Should().BeEmpty();
        file.Total.Should().BeNull();
        file.TotalRowNumber.Should().BeNull();
    }

    [Fact]
    public void Can_add_lines()
    {
        var file = new ParsedMobigoFile();
        var line = CreateLine();
        file.Lines.Add(line);
        file.Lines.Should().ContainSingle().Which.Should().BeSameAs(line);
    }

    [Fact]
    public void Can_add_issues()
    {
        var file = new ParsedMobigoFile();
        var issue = new ParsedMobigoIssue(5, ParsedMobigoIssueCodes.AmountMismatch);
        file.Issues.Add(issue);
        file.Issues.Should().ContainSingle().Which.Should().Be(issue);
    }

    [Fact]
    public void Can_set_total_and_total_row_number()
    {
        var file = new ParsedMobigoFile
        {
            Total = 1250.50m,
            TotalRowNumber = 10
        };

        file.Total.Should().Be(1250.50m);
        file.TotalRowNumber.Should().Be(10);
    }

    [Fact]
    public void Total_and_total_row_number_can_be_null()
    {
        var file = new ParsedMobigoFile
        {
            Total = null,
            TotalRowNumber = null
        };

        file.Total.Should().BeNull();
        file.TotalRowNumber.Should().BeNull();
    }

    private static ParsedMobigoLine CreateLine() => new()
    {
        RowNumber = 5,
        WorkOrder = "U012460",
        Status = "Klart",
        Customer = "Acme AB",
        ArticleNumber = "700002115",
        Name = "Material",
        DeliveryDate = new DateOnly(2026, 1, 10),
        Quantity = 2m,
        Unit = "st",
        Invoiced = true,
        UnitPrice = 100m,
        Discount = -0.10m,
        Amount = 180m
    };
}
