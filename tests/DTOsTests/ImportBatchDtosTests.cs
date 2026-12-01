using FluentAssertions;
using SeconSbtiBackend.Importing.ImportBatches;

namespace tests.DTOsTests;

public class ImportBatchResponseTests
{
    private static ImportBatchResponse CreateResponse(
        string source = "visma_4010",
        List<string>? fileNames = null,
        int rowCount = 100,
        bool canRevert = true)
    {
        return new ImportBatchResponse(
            Guid.NewGuid(),
            source,
            new DateTime(2026, 12, 1, 10, 30, 0),
            "test-user",
            fileNames ?? ["materials.xlsx"],
            rowCount,
            canRevert);
    }

    [Fact]
    public void Constructor_WhenAllPropertiesAreProvided_SetsAllProperties()
    {
        var id = Guid.NewGuid();
        const string source = "visma_4010";
        var importedAt = new DateTime(2026, 12, 1, 10, 30, 0);
        const string importedBy = "test-user";
        var fileNames = new List<string>
        {
            "materials.xlsx",
            "products.xlsx"
        };
        const int rowCount = 100;
        const bool canRevert = true;

        var result = new ImportBatchResponse(
            id,
            source,
            importedAt,
            importedBy,
            fileNames,
            rowCount,
            canRevert);

        result.Id.Should().Be(id);
        result.Source.Should().Be(source);
        result.ImportedAt.Should().Be(importedAt);
        result.ImportedBy.Should().Be(importedBy);
        result.FileNames.Should().BeEquivalentTo(fileNames);
        result.RowCount.Should().Be(rowCount);
        result.CanRevert.Should().BeTrue();
    }

    [Fact]
    public void Constructor_WhenCanRevertIsFalse_SetsCanRevertToFalse()
    {
        var result = CreateResponse(canRevert: false);
        result.CanRevert.Should().BeFalse();
    }

    [Fact]
    public void Constructor_WhenFileNamesAreEmpty_ReturnsEmptyFileNames()
    {
        var result = CreateResponse(fileNames: []);
        result.FileNames.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WhenRowCountIsZero_SetsRowCountToZero()
    {
        var result = CreateResponse(rowCount: 0);
        result.RowCount.Should().Be(0);
    }

    [Fact]
    public void Record_WhenCopiedWithModifiedRowCount_PreservesOtherProperties()
    {
        var original = CreateResponse(rowCount: 100);
        var updated = original with { RowCount = 50 };

        updated.RowCount.Should().Be(50);
        updated.Id.Should().Be(original.Id);
        updated.Source.Should().Be(original.Source);
        updated.ImportedAt.Should().Be(original.ImportedAt);
        updated.ImportedBy.Should().Be(original.ImportedBy);
        updated.FileNames.Should().BeEquivalentTo(original.FileNames);
        updated.CanRevert.Should().Be(original.CanRevert);
    }

    [Fact]
    public void Record_WhenCopied_RemainsEqualWhenPropertiesAreUnchanged()
    {
        var original = CreateResponse();
        var copy = original with { };
        copy.Should().Be(original);
    }
}
