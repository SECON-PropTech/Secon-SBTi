using System.Security.Cryptography;
using FluentAssertions;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Importing.Mobigo;
using SeconSbtiBackend.Models;
using Microsoft.EntityFrameworkCore;
using tests.ImportingTests.Mobigo;

namespace tests.ServiceTests.MobigoImportServiceTests;

public sealed class MobigoImportTests
{
    [Fact]
    public async Task ImportAsync_returns_invalid_user_when_user_does_not_exist()
    {
        await using var context = TestDatabase.Create();
        var service = new MobigoImportService(context);

        var result = await service.ImportAsync(
            MobigoImportTestHelper.CreateValidFileStream(),
            "export.xlsx",
            Guid.NewGuid(),
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.InvalidUser);
        result.Message.Should().Be(
            "Användarkontot finns inte längre. Kontakta en administratör.");

        context.ImportBatches.Should().BeEmpty();
        context.SoldProducts.Should().BeEmpty();
        context.MobigoMaterialLines.Should().BeEmpty();
    }

    [Fact]
    public async Task ImportAsync_returns_invalid_file_for_unsupported_extension()
    {
        await using var context = TestDatabase.Create();
        var user = await MobigoImportTestHelper.CreateUserAsync(context);
        var service = new MobigoImportService(context);

        var result = await service.ImportAsync(
            new MemoryStream([1, 2, 3]),
            "export.csv",
            user.Id,
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.InvalidFile);
        result.Message.Should().Be("Endast .xlsx- och .xls-filer stöds.");

        context.ImportBatches.Should().BeEmpty();
        context.SoldProducts.Should().BeEmpty();
        context.MobigoMaterialLines.Should().BeEmpty();
    }

    [Fact]
    public async Task ImportAsync_saves_batch_file_product_and_material_line()
    {
        await using var context = TestDatabase.Create();

        var user = await MobigoImportTestHelper.CreateUserAsync(context);
        var service = new MobigoImportService(context);

        var result = await service.ImportAsync(
            MobigoImportTestHelper.CreateValidFileStream(),
            "export.xlsx",
            user.Id,
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.Ok);
        result.Response.Should().NotBeNull();
        result.Response!.ImportBatchId.Should().NotBeNull();

        var batch = context.ImportBatches.Should().ContainSingle().Subject;

        result.Response.ImportBatchId.Should().Be(batch.Id);
        batch.Source.Should().Be(MobigoImportService.Source);
        batch.ImportedBy.Should().Be(user.Id);

        var file = context.ImportBatchFiles.Should().ContainSingle().Subject;

        file.Name.Should().Be("export.xlsx");
        file.ImportBatchId.Should().Be(batch.Id);

        var product = context.SoldProducts.Should().ContainSingle().Subject;

        product.ArticleNo.Should().Be("700002115");
        product.Name.Should().Be("Material");
        product.MeasurementQuality.Should().Be("estimated");

        var line = context.MobigoMaterialLines.Should().ContainSingle().Subject;

        line.ImportBatchId.Should().Be(batch.Id);
        line.ProductId.Should().Be(product.Id);
        line.MobigoWorkOrderId.Should().Be("10001");
        line.Quantity.Should().Be(2m);
        line.Date.Should().Be(new DateOnly(2026, 1, 10));
        line.MeasurementQuality.Should().Be("measured");
    }

    [Fact]
    public async Task ImportAsync_does_not_save_when_file_was_already_imported()
    {
        await using var context = TestDatabase.Create();

        var user = await MobigoImportTestHelper.CreateUserAsync(context);
        var bytes = MobigoImportTestHelper.CreateValidFile();

        var batch = new ImportBatch
        {
            Id = Guid.NewGuid(),
            Source = MobigoImportService.Source,
            ImportedBy = user.Id,
            CreatedAt = DateTime.UtcNow
        };

        batch.ImportBatchFiles.Add(new ImportBatchFile
        {
            Id = Guid.NewGuid(),
            Name = "previous.xlsx",
            FileHash = Convert.ToHexStringLower(SHA256.HashData(bytes))
        });

        context.ImportBatches.Add(batch);
        await context.SaveChangesAsync();

        var service = new MobigoImportService(context);

        var result = await service.ImportAsync(
            new MemoryStream(bytes),
            "export.xlsx",
            user.Id,
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.Blocked);
        result.Response!.CanImport.Should().BeFalse();
        result.Response.Blockers.Should().Contain(MobigoBlockers.FileAlreadyImported);

        context.ImportBatches.Should().ContainSingle();
        context.SoldProducts.Should().BeEmpty();
        context.MobigoMaterialLines.Should().BeEmpty();
    }


    [Fact]
    public async Task ImportAsync_returns_blocked_when_same_file_is_imported_concurrently()
    {
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(databaseName).Options;
        var userId = Guid.NewGuid();
        var fileBytes = MobigoImportTestHelper.CreateValidFile();
        var fileHash = Convert.ToHexStringLower(SHA256.HashData(fileBytes));

        await using (var seedContext = new ApplicationDbContext(options))
        {
            seedContext.AppUsers.Add(new AppUser
            {
                Id = userId,
                FirstName = "Test",
                LastName = "User",
                CreatedAt = DateTime.UtcNow
            });

            await seedContext.SaveChangesAsync();
        }

        // Add interceptor to the context used by the service.
        var interceptor = new MobigoImportRaceConditionInterceptor(
            options,
            userId,
            fileHash);

        var serviceOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName).AddInterceptors(interceptor).Options;

        await using var context = new ApplicationDbContext(serviceOptions);
        var service = new MobigoImportService(context);

        var result = await service.ImportAsync(
            new MemoryStream(fileBytes),
            "test.xlsx",
            userId,
            CancellationToken.None);

        result.Status.Should().Be(MobigoImportStatus.Blocked);
        result.Response!.Blockers.Should().Contain(MobigoBlockers.FileAlreadyImported);
        context.ChangeTracker.Clear();

        (await context.ImportBatchFiles.CountAsync()).Should().Be(1);
        (await context.ImportBatches.CountAsync()).Should().Be(1);
        (await context.SoldProducts.CountAsync()).Should().Be(0);
        (await context.MobigoMaterialLines.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task ImportAsync_rethrows_DbUpdateException_when_retry_can_still_import()
    {
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(databaseName).Options;
        var userId = Guid.NewGuid();
        var fileBytes = MobigoImportTestHelper.CreateValidFile();
        var fileHash = Convert.ToHexStringLower(SHA256.HashData(fileBytes));

        // Create user without interceptor.
        await using (var seedContext = new ApplicationDbContext(options))
        {
            seedContext.AppUsers.Add(new AppUser
            {
                Id = userId,
                FirstName = "Test",
                LastName = "User",
                CreatedAt = DateTime.UtcNow
            });

            await seedContext.SaveChangesAsync();
        }

        // Interceptor throws, but does not create a competing import.
        var interceptor = new MobigoImportRaceConditionInterceptor(
            options,
            userId,
            fileHash,
            createCompetingImport: false);

        var serviceOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName).AddInterceptors(interceptor).Options;

        await using var context = new ApplicationDbContext(serviceOptions);
        var service = new MobigoImportService(context);

        Func<Task> act = () => service.ImportAsync(
            new MemoryStream(fileBytes),
            "test.xlsx",
            userId,
            CancellationToken.None);

        await act.Should().ThrowAsync<DbUpdateException>();
    }
}
