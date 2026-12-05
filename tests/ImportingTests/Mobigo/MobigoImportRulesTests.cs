using FluentAssertions;
using SeconSbtiBackend.Importing.Mobigo;

namespace tests.ImportingTests.Mobigo;

public class MobigoImportRulesTests
{

    /******************Hepler********************/
    private static ParsedMobigoLine CreateLine(
        string? articleNumber = "ART-100",
        string? status = "Klart",
        string? unit = "st")
    {
        return new ParsedMobigoLine
        {
            RowNumber = 1,
            WorkOrder = "WO-100",
            ArticleNumber = articleNumber,
            Status = status,
            Unit = unit
        };
    }

    [Fact]
    public void SkipReason_WhenArticleNumberIsNull_ReturnsWithoutArticleNumber()
    {
        var line = CreateLine(articleNumber: null);
        var result = MobigoImportRules.SkipReason(line);
        result.Should().Be(MobigoSkipReasons.WithoutArticleNumber);
    }

    [Fact]
    public void SkipReason_WhenStatusIsNull_ReturnsNotFinished()
    {
        var line = CreateLine(status: null);
        var result = MobigoImportRules.SkipReason(line);
        result.Should().Be(MobigoSkipReasons.NotFinished);
    }

    [Theory]
    [InlineData("Pågående")]
    [InlineData("Ej påbörjad")]
    [InlineData("Avbruten")]
    [InlineData("")]
    [InlineData("Arkiverad")]
    public void SkipReason_WhenStatusIsNotFinished_ReturnsNotFinished(string status)
    {
        var line = CreateLine(status: status);
        var result = MobigoImportRules.SkipReason(line);
        result.Should().Be(MobigoSkipReasons.NotFinished);
    }

    [Theory]
    [InlineData("Arkiverat")]
    [InlineData("Klart")]
    [InlineData("ARKIVERAT")]
    [InlineData("KLART")]
    [InlineData("arkiverat")]
    [InlineData("klart")]
    public void SkipReason_WhenStatusIsFinished_ReturnsNull(string status)
    {
        var line = CreateLine(status: status);
        var result = MobigoImportRules.SkipReason(line);
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("tim")]
    [InlineData("kg")]
    [InlineData("m")]
    [InlineData("liter")]
    [InlineData("h")]
    [InlineData("")]
    public void SkipReason_WhenUnitIsNotPiece_ReturnsOtherUnit(string unit)
    {
        var line = CreateLine(unit: unit);
        var result = MobigoImportRules.SkipReason(line);
        result.Should().Be(MobigoSkipReasons.OtherUnit);
    }

    [Theory]
    [InlineData("st")]
    [InlineData("ST")]
    [InlineData("St")]
    [InlineData("sT")]
    public void SkipReason_WhenUnitIsPiece_ReturnsNull(string unit)
    {
        var line = CreateLine(unit: unit);
        var result = MobigoImportRules.SkipReason(line);
        result.Should().BeNull();
    }

    [Fact]
    public void SkipReason_WhenUnitIsNull_ReturnsNull()
    {
        var line = CreateLine(unit: null);
        var result = MobigoImportRules.SkipReason(line);
        result.Should().BeNull();
    }

    [Fact]
    public void SkipReason_WhenAllRulesAreSatisfied_ReturnsNull()
    {
        var line = CreateLine(
            articleNumber: "ART-100",
            status: "Klart",
            unit: "st");

        var result = MobigoImportRules.SkipReason(line);
        result.Should().BeNull();
    }

    [Fact]
    public void SkipReason_WhenArticleNumberIsNullAndStatusIsInvalid_ReturnsWithoutArticleNumber()
    {
        var line = CreateLine(
            articleNumber: null,
            status: "Pågående",
            unit: "kg");

        var result = MobigoImportRules.SkipReason(line);
        result.Should().Be(MobigoSkipReasons.WithoutArticleNumber);
    }

    [Fact]
    public void SkipReason_WhenStatusIsInvalidAndUnitIsInvalid_ReturnsNotFinished()
    {
        var line = CreateLine(
            articleNumber: "ART-100",
            status: "Pågående",
            unit: "kg");

        var result = MobigoImportRules.SkipReason(line);
        result.Should().Be(MobigoSkipReasons.NotFinished);
    }

}
