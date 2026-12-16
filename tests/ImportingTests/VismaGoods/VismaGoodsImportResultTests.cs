using FluentAssertions;
using SeconSbtiBackend.Importing.VismaGoods;

namespace tests.ImportingTests.VismaGoods;

public class VismaGoodsImportResultTests
{
    [Fact]
    public void Should_create_result_with_status_only()
    {
        var result = new VismaGoodsImportResult(
             VismaGoodsImportStatus.Ok);

        result.Status.Should().Be(VismaGoodsImportStatus.Ok);
        result.Response.Should().BeNull();
        result.Message.Should().BeNull();
    }

    [Fact]
    public void Should_create_result_with_all_properties()
    {
        var response = new VismaGoodsImportResponse
        {
            FileName = "visma.xlsx",
            Accounts = [],
            Blockers = [],
            Warnings = [],
            Issues = [],
            ToImport = new VismaGoodsRowsSummary(0, 0),
            AlreadyImported = new VismaGoodsRowsSummary(0, 0),
            WithoutSupplier = new VismaGoodsRowsSummary(0, 0),
            NewSuppliers = [],
            RowsWithoutSupplier = []
        };

        var result = new VismaGoodsImportResult(
            VismaGoodsImportStatus.Ok,
            response,
            "Importen lyckades.");

        result.Status.Should().Be(VismaGoodsImportStatus.Ok);
        result.Response.Should().BeSameAs(response);
        result.Message.Should().Be("Importen lyckades.");
    }

    [Fact]
    public void Should_support_record_equality()
    {
        var first = new VismaGoodsImportResult(
            VismaGoodsImportStatus.Ok,
            null,
            "Klart");

        var second = new VismaGoodsImportResult(
            VismaGoodsImportStatus.Ok,
            null,
            "Klart");

        first.Should().Be(second);
    }
}