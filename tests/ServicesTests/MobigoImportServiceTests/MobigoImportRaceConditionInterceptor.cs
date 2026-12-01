
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Models;

namespace tests.ServiceTests.MobigoImportServiceTests;

internal sealed class MobigoImportRaceConditionInterceptor(
    DbContextOptions<ApplicationDbContext> competingOptions,
    Guid importedBy,
    string fileHash,
    bool createCompetingImport = true)
    : SaveChangesInterceptor
{
    private bool _hasTriggered;

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (!_hasTriggered)
        {
            _hasTriggered = true;

            if (createCompetingImport)
            {
                await using var competingContext =
                    new ApplicationDbContext(competingOptions);

                var batch = new ImportBatch
                {
                    Id = Guid.NewGuid(),
                    Source = "mobigo",
                    ImportedBy = importedBy,
                    CreatedAt = DateTime.UtcNow
                };

                batch.ImportBatchFiles.Add(new ImportBatchFile
                {
                    Id = Guid.NewGuid(),
                    Name = "competing.xlsx",
                    FileHash = fileHash
                });

                competingContext.ImportBatches.Add(batch);
                await competingContext.SaveChangesAsync(cancellationToken);
            }

            throw new DbUpdateException("Simulated concurrent import.");
        }

        return result;
    }
}
