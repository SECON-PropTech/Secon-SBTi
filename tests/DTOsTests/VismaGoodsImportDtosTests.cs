using FluentAssertions;
using SeconSbtiBackend.Importing.VismaGoods;
using Xunit;

namespace tests.DTOsTests;

public class VismaGoodsImportDtosTests
{
    [Fact]
    public void VismaGoodsImportResponse_stores_all_properties()
    {
        var importedAt = new DateTime(2026, 11, 19, 10, 0, 0);
        var batchId = Guid.NewGuid();

        var account = new VismaGoodsAccountResponse("4010", "Inköp material");
        var issue = new VismaGoodsIssueResponse(7, "BalanceMismatch");
        var previousImport = new VismaGoodsPreviousImportResponse(importedAt, "admin");
        var toImport = new VismaGoodsRowsSummary(2, 4159.60m);
        var alreadyImported = new VismaGoodsRowsSummary(1, 1000m);
        var withoutSupplier = new VismaGoodsRowsSummary(1, 500m);
        var rowWithoutSupplier = new VismaGoodsRowResponse(
            8, "4010", "L6", new DateOnly(2026, 2, 3), "Inköp material", 500m);

        var response = new VismaGoodsImportResponse
        {
            FileName = "visma.xlsx",
            Company = "Secon AB",
            PeriodFrom = new DateOnly(2026, 1, 1),
            PeriodTo = new DateOnly(2026, 9, 30),
            IsPreliminary = true,
            Accounts = [account],
            CanImport = true,
            Blockers = [],
            Warnings = ["PreliminaryReport"],
            Issues = [issue],
            PreviousImport = previousImport,
            ToImport = toImport,
            AlreadyImported = alreadyImported,
            WithoutSupplier = withoutSupplier,
            NewSuppliers = ["IMI Hydronic Engineering AB"],
            RowsWithoutSupplier = [rowWithoutSupplier],
            ImportBatchId = batchId
        };

        response.FileName.Should().Be("visma.xlsx");
        response.Company.Should().Be("Secon AB");
        response.PeriodFrom.Should().Be(new DateOnly(2026, 1, 1));
        response.PeriodTo.Should().Be(new DateOnly(2026, 9, 30));
        response.IsPreliminary.Should().BeTrue();
        response.Accounts.Should().ContainSingle().Which.Should().Be(account);
        response.CanImport.Should().BeTrue();
        response.Blockers.Should().BeEmpty();
        response.Warnings.Should().ContainSingle("PreliminaryReport");
        response.Issues.Should().ContainSingle().Which.Should().Be(issue);
        response.PreviousImport.Should().Be(previousImport);
        response.ToImport.Should().Be(toImport);
        response.AlreadyImported.Should().Be(alreadyImported);
        response.WithoutSupplier.Should().Be(withoutSupplier);
        response.NewSuppliers.Should().ContainSingle("IMI Hydronic Engineering AB");
        response.RowsWithoutSupplier.Should().ContainSingle().Which.Should().Be(rowWithoutSupplier);
        response.ImportBatchId.Should().Be(batchId);
    }

    [Fact]
    public void VismaGoodsImportResponse_allows_null_optional_properties()
    {
        var response = CreateResponse();

        response.Company.Should().BeNull();
        response.PeriodFrom.Should().BeNull();
        response.PeriodTo.Should().BeNull();
        response.PreviousImport.Should().BeNull();
        response.ImportBatchId.Should().BeNull();
    }

    [Fact]
    public void VismaGoodsAccountResponse_stores_values()
    {
        var account = new VismaGoodsAccountResponse("4010", "Inköp material");
        account.Number.Should().Be("4010");
        account.Name.Should().Be("Inköp material");
    }

    [Fact]
    public void VismaGoodsIssueResponse_stores_values()
    {
        var issue = new VismaGoodsIssueResponse(7, "BalanceMismatch");
        issue.RowNumber.Should().Be(7);
        issue.Code.Should().Be("BalanceMismatch");
    }

    [Fact]
    public void VismaGoodsPreviousImportResponse_stores_values()
    {
        var importedAt = new DateTime(2026, 11, 19, 10, 0, 0);
        var previousImport = new VismaGoodsPreviousImportResponse(
            importedAt,
            "admin");

        previousImport.ImportedAt.Should().Be(importedAt);
        previousImport.ImportedBy.Should().Be("admin");
    }

    [Fact]
    public void VismaGoodsRowsSummary_stores_values()
    {
        var summary = new VismaGoodsRowsSummary(5, 4159.60m);
        summary.Count.Should().Be(5);
        summary.NetSek.Should().Be(4159.60m);
    }

    [Fact]
    public void VismaGoodsRowResponse_stores_values()
    {
        var row = new VismaGoodsRowResponse(
            7,
            "4010",
            "L5",
            new DateOnly(2026, 1, 1),
            "Inköp material",
            3159.60m);

        row.RowNumber.Should().Be(7);
        row.Account.Should().Be("4010");
        row.Voucher.Should().Be("L5");
        row.Date.Should().Be(new DateOnly(2026, 1, 1));
        row.Text.Should().Be("Inköp material");
        row.NetSek.Should().Be(3159.60m);
    }

    [Fact]
    public void VismaGoodsBlockers_contains_expected_values()
    {
        VismaGoodsBlockers.FileAlreadyImported.Should().Be("FileAlreadyImported");
        VismaGoodsBlockers.ReconciliationFailed.Should().Be("ReconciliationFailed");
        VismaGoodsBlockers.DuplicateInvoiceNumber.Should().Be("DuplicateInvoiceNumber");
        VismaGoodsBlockers.NothingToImport.Should().Be("NothingToImport");
    }

    [Fact]
    public void VismaGoodsWarnings_contains_expected_values()
    {
        VismaGoodsWarnings.PreliminaryReport.Should().Be("PreliminaryReport");
        VismaGoodsWarnings.RowsWithoutSupplier.Should().Be("RowsWithoutSupplier");
    }

    private static VismaGoodsImportResponse CreateResponse() =>
        new()
        {
            FileName = "visma.xlsx",
            Accounts = [],
            CanImport = false,
            Blockers = [],
            Warnings = [],
            Issues = [],
            ToImport = new VismaGoodsRowsSummary(0, 0m),
            AlreadyImported = new VismaGoodsRowsSummary(0, 0m),
            WithoutSupplier = new VismaGoodsRowsSummary(0, 0m),
            NewSuppliers = [],
            RowsWithoutSupplier = []
        };
}
