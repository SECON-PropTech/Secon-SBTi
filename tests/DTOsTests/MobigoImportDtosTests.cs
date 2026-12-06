using FluentAssertions;
using SeconSbtiBackend.Importing.Mobigo;

namespace tests.DTOsTests;

public class MobigoImportResponseTests
{
    [Fact]
    public void Constructor_WhenAllPropertiesAreProvided_SetsAllProperties()
    {
        var deliveryDateFrom = new DateOnly(2026, 1, 1);
        var deliveryDateTo = new DateOnly(2026, 1, 31);
        var previousImport = new MobigoPreviousImportResponse(
            new DateTime(2026, 1, 1, 10, 0, 0), "test-user");

        var response = CreateResponse() with
        {
            DeliveryDateFrom = deliveryDateFrom,
            DeliveryDateTo = deliveryDateTo,
            Total = 1500.50m,
            FileTotal = 1500.50m,
            CanImport = true,
            PreviousImport = previousImport,
            ImportBatchId = Guid.NewGuid()
        };

        response.FileName.Should().Be("materials.xlsx");
        response.DeliveryDateFrom.Should().Be(deliveryDateFrom);
        response.DeliveryDateTo.Should().Be(deliveryDateTo);
        response.Total.Should().Be(1500.50m);
        response.FileTotal.Should().Be(1500.50m);
        response.CanImport.Should().BeTrue();
        response.PreviousImport.Should().Be(previousImport);
        response.ImportBatchId.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WhenOptionalPropertiesAreNull_AllowsNullValues()
    {
        var response = CreateResponse();
        response.DeliveryDateFrom.Should().BeNull();
        response.DeliveryDateTo.Should().BeNull();
        response.FileTotal.Should().BeNull();
        response.PreviousImport.Should().BeNull();
        response.ImportBatchId.Should().BeNull();
    }

    [Fact]
    public void Constructor_WhenCollectionsAreEmpty_ReturnsEmptyCollections()
    {
        var response = CreateResponse();
        response.Blockers.Should().BeEmpty();
        response.Warnings.Should().BeEmpty();
        response.Issues.Should().BeEmpty();
        response.LinesToImport.Should().BeEmpty();
        response.ChangedLines.Should().BeEmpty();
        response.NewProducts.Should().BeEmpty();
        response.SkippedRows.Should().BeEmpty();
    }

    [Fact]
    public void Record_WhenCopiedWithModifiedProperties_PreservesOtherProperties()
    {
        var original = CreateResponse();
        var batchId = Guid.NewGuid();
        var updated = original with
        {
            CanImport = true,
            Total = 500m,
            ImportBatchId = batchId
        };
        updated.CanImport.Should().BeTrue();
        updated.Total.Should().Be(500m);
        updated.ImportBatchId.Should().Be(batchId);

        updated.FileName.Should().Be(original.FileName);
        updated.Blockers.Should().BeEquivalentTo(original.Blockers);
        updated.Warnings.Should().BeEquivalentTo(original.Warnings);
    }

    [Fact]
    public void Record_WhenCopiedWithoutChanges_RemainsEqual()
    {
        var original = CreateResponse();
        var copy = original with { };
        copy.Should().Be(original);
    }

    [Fact]
    public void Constructor_WhenFileTotalIsDifferentFromTotal_PreservesBothValues()
    {
        var response = CreateResponse() with
        {
            Total = 1000m,
            FileTotal = 950m
        };
        response.Total.Should().Be(1000m);
        response.FileTotal.Should().Be(950m);
    }

    private static MobigoImportResponse CreateResponse()
    {
        return new MobigoImportResponse
        {
            FileName = "materials.xlsx",
            CanImport = false,
            Blockers = [],
            Warnings = [],
            Issues = [],
            ToImport = new MobigoLinesSummary(0, 0, 0),
            AlreadyImported = new MobigoLinesSummary(0, 0, 0),
            LinesToImport = [],
            ChangedLines = [],
            NewProducts = [],
            SkippedRows = []
        };
    }

}

public class MobigoImportModelsTests
{
    [Fact]
    public void MobigoIssueResponse_SetsAllProperties()
    {
        var result = new MobigoIssueResponse(10, "QuantityMissing");
        result.RowNumber.Should().Be(10);
        result.Code.Should().Be("QuantityMissing");
    }

    [Fact]
    public void MobigoPreviousImportResponse_SetsAllProperties()
    {
        var importedAt = new DateTime(2026, 12, 1, 10, 0, 0);
        var result = new MobigoPreviousImportResponse(importedAt, "test-user");
        result.ImportedAt.Should().Be(importedAt);
        result.ImportedBy.Should().Be("test-user");
    }

    [Fact]
    public void MobigoLinesSummary_SetsAllProperties()
    {
        var result = new MobigoLinesSummary(10, 15, 125.50m);
        result.Lines.Should().Be(10);
        result.Rows.Should().Be(15);
        result.Quantity.Should().Be(125.50m);
    }

    [Fact]
    public void MobigoLineResponse_SetsAllProperties()
    {
        var deliveryDate = new DateOnly(2026, 12, 1);
        var rowNumbers = new List<int> { 2, 3, 4 };
        var result = new MobigoLineResponse(
            "WO-100",
            "ART-100",
            "Test product",
            true,
            deliveryDate,
            25.50m,
            rowNumbers);

        result.WorkOrder.Should().Be("WO-100");
        result.ArticleNumber.Should().Be("ART-100");
        result.ProductName.Should().Be("Test product");
        result.IsNewProduct.Should().BeTrue();
        result.DeliveryDate.Should().Be(deliveryDate);
        result.Quantity.Should().Be(25.50m);
        result.RowNumbers.Should().BeEquivalentTo(rowNumbers);
    }

    [Fact]
    public void MobigoChangedLineResponse_SetsAllProperties()
    {
        var deliveryDate = new DateOnly(2026, 12, 1);
        var rowNumbers = new List<int> { 5, 6 };

        var result = new MobigoChangedLineResponse(
            "WO-200",
            "ART-200",
            "Changed product",
            deliveryDate,
            20m,
            15m,
            rowNumbers);

        result.WorkOrder.Should().Be("WO-200");
        result.ArticleNumber.Should().Be("ART-200");
        result.ProductName.Should().Be("Changed product");
        result.DeliveryDate.Should().Be(deliveryDate);
        result.Quantity.Should().Be(20m);
        result.ImportedQuantity.Should().Be(15m);
        result.RowNumbers.Should().BeEquivalentTo(rowNumbers);
    }

    [Fact]
    public void MobigoNewProductResponse_SetsAllProperties()
    {
        var result = new MobigoNewProductResponse("ART-300", "New product");
        result.ArticleNumber.Should().Be("ART-300");
        result.Name.Should().Be("New product");
    }

    [Fact]
    public void MobigoSkippedRowResponse_SetsAllProperties()
    {
        var deliveryDate = new DateOnly(2026, 12, 1);
        var result = new MobigoSkippedRowResponse(
            10,
            "Invalid row",
            "WO-300",
            "Active",
            "ART-300",
            "Test product",
            deliveryDate,
            10.5m,
            "st");

        result.RowNumber.Should().Be(10);
        result.Reason.Should().Be("Invalid row");
        result.WorkOrder.Should().Be("WO-300");
        result.Status.Should().Be("Active");
        result.ArticleNumber.Should().Be("ART-300");
        result.Name.Should().Be("Test product");
        result.DeliveryDate.Should().Be(deliveryDate);
        result.Quantity.Should().Be(10.5m);
        result.Unit.Should().Be("st");
    }

    [Fact]
    public void MobigoSkippedRowResponse_WhenOptionalPropertiesAreNull_AllowsNullValues()
    {
        var result = new MobigoSkippedRowResponse(
            10,
            "Invalid row",
            "WO-300",
            null,
            null,
            null,
            null,
            null,
            null);

        result.Status.Should().BeNull();
        result.ArticleNumber.Should().BeNull();
        result.Name.Should().BeNull();
        result.DeliveryDate.Should().BeNull();
        result.Quantity.Should().BeNull();
        result.Unit.Should().BeNull();
    }
}

public class MobigoConstantsTests
{
    [Fact]
    public void MobigoBlockers_ContainsExpectedValues()
    {
        MobigoBlockers.FileAlreadyImported.Should().Be("FileAlreadyImported");
        MobigoBlockers.ReconciliationFailed.Should().Be("ReconciliationFailed");
        MobigoBlockers.InvalidRows.Should().Be("InvalidRows");
        MobigoBlockers.NothingToImport.Should().Be("NothingToImport");
    }

    [Fact]
    public void MobigoWarnings_ContainsExpectedValues()
    {
        MobigoWarnings.RowsSkipped.Should().Be("RowsSkipped");
        MobigoWarnings.ChangedSinceImport.Should().Be("ChangedSinceImport");
    }

    [Fact]
    public void MobigoIssueCodes_ContainsExpectedValues()
    {
        MobigoIssueCodes.WorkOrderMissing.Should().Be("WorkOrderMissing");
        MobigoIssueCodes.DeliveryDateMissing.Should().Be("DeliveryDateMissing");
        MobigoIssueCodes.QuantityMissing.Should().Be("QuantityMissing");
        MobigoIssueCodes.QuantityNegative.Should().Be("QuantityNegative");
    }
}


