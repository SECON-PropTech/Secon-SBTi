
using FluentAssertions;
using SeconSbtiBackend.Importing.Mobigo;
using Xunit;

namespace tests.ImportingTests.Mobigo;

public class ParsedMobigoIssueTests
{
    [Fact]
    public void Stores_row_number_and_code()
    {
        var issue = new ParsedMobigoIssue(7,ParsedMobigoIssueCodes.AmountMismatch);
        issue.RowNumber.Should().Be(7);
        issue.Code.Should().Be("AmountMismatch");
    }

    [Fact]
    public void Two_issues_with_same_values_are_equal()
    {
        var first = new ParsedMobigoIssue(7, ParsedMobigoIssueCodes.TotalMismatch);
        var second = new ParsedMobigoIssue(7,ParsedMobigoIssueCodes.TotalMismatch);
        first.Should().Be(second);
    }

    [Fact]
    public void Two_issues_with_different_rows_are_not_equal()
    {
        var first = new ParsedMobigoIssue(7, ParsedMobigoIssueCodes.TotalMismatch);
        var second = new ParsedMobigoIssue(8, ParsedMobigoIssueCodes.TotalMismatch);
        first.Should().NotBe(second);
    }

    [Fact]
    public void Two_issues_with_different_codes_are_not_equal()
    {
        var first = new ParsedMobigoIssue(7, ParsedMobigoIssueCodes.TotalMismatch);
        var second = new ParsedMobigoIssue(7, ParsedMobigoIssueCodes.AmountMismatch);
        first.Should().NotBe(second);
    }

    [Fact]
    public void Issue_codes_have_expected_values()
    {
        ParsedMobigoIssueCodes.TotalMissing.Should().Be("TotalMissing");
        ParsedMobigoIssueCodes.TotalMismatch.Should().Be("TotalMismatch");
        ParsedMobigoIssueCodes.AmountMismatch.Should().Be("AmountMismatch");
    }
}
