using FluentAssertions;
using SeconSbtiBackend.Importing.ImportBatches;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Importing.Mobigo;
using tests;
using Xunit;

namespace tests.ServicesTests;

public sealed class ImportBatchServiceTests
{

    /************************Helper************************/
    private static async Task<AppUser> CreateUserAsync(ApplicationDbContext context)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "User",
            CreatedAt = DateTime.UtcNow
        };

        context.Add(user);
        await context.SaveChangesAsync();

        return user;
    }

    private static ImportBatch CreateBatch(
        AppUser user,
        string source,
        DateTime createdAt,
        Guid? id = null)
    {
        return new ImportBatch
        {
            Id = id ?? Guid.NewGuid(),
            Source = source,
            ImportedBy = user.Id,
            CreatedAt = createdAt,
            ImportedByNavigation = user
        };
    }

    [Fact]
    public async Task GetAllAsync_returns_empty_list_when_no_batches_exist()
    {
        await using var context = TestDatabase.Create();
        var sut = new ImportBatchService(context);

        var result = await sut.GetAllAsync(CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_returns_batches_newest_first()
    {
        await using var context = TestDatabase.Create();
        var user = await CreateUserAsync(context);
        var olderId = Guid.NewGuid();
        var newerId = Guid.NewGuid();

        context.ImportBatches.AddRange(
            CreateBatch(
                user,
                "visma_4010",
                new DateTime(2026, 1, 1),
                olderId),
            CreateBatch(
                user,
                "visma_services",
                new DateTime(2026, 2, 1),
                newerId));

        await context.SaveChangesAsync();

        var sut = new ImportBatchService(context);
        var result = await sut.GetAllAsync(CancellationToken.None);
        result.Should().HaveCount(2);
        result[0].Id.Should().Be(newerId);
        result[1].Id.Should().Be(olderId);
    }

    [Fact]
    public async Task GetAllAsync_marks_only_latest_mobigo_import_as_revertible()
    {
        await using var context = TestDatabase.Create();

        // Arrange
        var user = await CreateUserAsync(context);

        var olderId = Guid.NewGuid();
        var newerId = Guid.NewGuid();

        context.ImportBatches.AddRange(
            CreateBatch(
                user,
                MobigoImportService.Source,
                new DateTime(2026, 1, 1),
                olderId),
            CreateBatch(
                user,
                MobigoImportService.Source,
                new DateTime(2026, 2, 1),
                newerId));

        await context.SaveChangesAsync();

        var sut = new ImportBatchService(context);

        // Act
        var result = await sut.GetAllAsync(CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);

        result.Single(batch => batch.Id == olderId)
            .CanRevert.Should().BeFalse();

        result.Single(batch => batch.Id == newerId)
            .CanRevert.Should().BeTrue();
    }   

    /************************DELETE****************************/
    [Fact]
    public async Task DeleteAsync_returns_not_found_when_batch_does_not_exist()
    {
        await using var context = TestDatabase.Create();
        var sut = new ImportBatchService(context);
        var result = await sut.DeleteAsync(Guid.NewGuid(),CancellationToken.None);
        result.Should().Be(ImportBatchDeleteResult.NotFound);
    }

    [Fact]
    public async Task DeleteAsync_returns_later_import_exists_for_older_mobigo_batch()
    {
        await using var context = TestDatabase.Create();
        var user = await CreateUserAsync(context);

        var older = CreateBatch(
            user,
            MobigoImportService.Source,
            new DateTime(2026, 1, 1));

        var newer = CreateBatch(
            user,
            MobigoImportService.Source,
            new DateTime(2026, 2, 1));

        context.AddRange(older, newer);
        await context.SaveChangesAsync();
        
        var sut = new ImportBatchService(context);
        var result = await sut.DeleteAsync(older.Id, CancellationToken.None);
        result.Should().Be(ImportBatchDeleteResult.LaterImportExists);
        context.ImportBatches.Should().HaveCount(2);
    }

    [Fact]
    public async Task DeleteAsync_does_not_block_non_mobigo_batch_when_later_mobigo_exists()
    {
        await using var context = TestDatabase.Create();
        var user = await CreateUserAsync(context);

        var visma = CreateBatch(
            user,
            "visma_4010",
            new DateTime(2026, 1, 1));

        var mobigo = CreateBatch(
            user,
            MobigoImportService.Source,
            new DateTime(2026, 2, 1));

        context.AddRange(visma, mobigo);
        await context.SaveChangesAsync();

        var sut = new ImportBatchService(context);
        var act = () => sut.DeleteAsync(visma.Id, CancellationToken.None);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}