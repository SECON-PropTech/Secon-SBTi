using FluentAssertions;
using SeconSbtiBackend.Validation;

namespace tests.ValidationTests;

public class ExcelTextTests
{
    [Theory]
    [InlineData("12848324-3289")]
    [InlineData("01-01-2025 : 01-01-2026")]
    [InlineData("Ashell & Nogåt")]
    public void Leaves_regular_text_unchanged(string value)
    {
        ExcelText.Escape(value).Should().Be(value);
    }

    [Theory]
    [InlineData("=1+1")]
    [InlineData("+1+1")]
    [InlineData("-1+1")]
    [InlineData("@SUM(A1)")]
    [InlineData("\t=1+1")]
    [InlineData("\r=1+1")]
    public void Prefixes_formula_like_text(string value)
    {
        ExcelText.Escape(value).Should().Be("'" + value);
    }
}
