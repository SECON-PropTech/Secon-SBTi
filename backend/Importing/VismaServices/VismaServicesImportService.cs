using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Importing.Visma;
using SeconSbtiBackend.Models;

namespace SeconSbtiBackend.Importing.VismaServices;

/// <summary>
/// Imports purchased services (scope 3.1) from a Resultatrapport, which has one amount per account and period.
/// Only accounts that are mapped to a service category (the Tjänstekonton page) are saved.
/// </summary>
public sealed class VismaServicesImportService(ApplicationDbContext context) : IVismaServicesImportService
{
    public const long MaxFileSize = 10 * 1024 * 1024;

    private const string Source = "visma_services";
    private const string WholeCompany = "Hela företaget";

    private static readonly string[] AllowedExtensions = [".xlsx", ".xls"];

    public async Task<VismaServicesImportResult> PreviewAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken)
    {
        try
        {
            var file = await ReadFileAsync(content, fileName, cancellationToken);
            var response = await AnalyzeAsync(file, cancellationToken);

            return new VismaServicesImportResult(VismaServicesImportStatus.Ok, response);
        }
        catch (VismaFileFormatException ex)
        {
            return new VismaServicesImportResult(VismaServicesImportStatus.InvalidFile, Message: ex.Message);
        }
    }

    public async Task<VismaServicesImportResult> ImportAsync(
        Stream content,
        string fileName,
        Guid importedBy,
        CancellationToken cancellationToken)
    {
        if (!await context.AppUsers.AnyAsync(user => user.Id == importedBy, cancellationToken))
        {
            return new VismaServicesImportResult(
                VismaServicesImportStatus.InvalidUser,
                Message: "Användarkontot finns inte längre. Kontakta en administratör.");
        }

        UploadedFile file;
        VismaServicesImportResponse response;

        try
        {
            file = await ReadFileAsync(content, fileName, cancellationToken);
            response = await AnalyzeAsync(file, cancellationToken);
        }
        catch (VismaFileFormatException ex)
        {
            return new VismaServicesImportResult(VismaServicesImportStatus.InvalidFile, Message: ex.Message);
        }

        if (!response.CanImport)
        {
            return new VismaServicesImportResult(VismaServicesImportStatus.Blocked, response);
        }

        var batchId = AddBatch(file, response, importedBy);

        try
        {
            // One save, so the batch, the file and the purchased services are saved together or not at all.
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another import can have saved the same file between our check and our save.
            // The unique index on the file hash stops it, and a new check then tells the user why.
            context.ChangeTracker.Clear();
            var retry = await AnalyzeAsync(file, cancellationToken);

            if (retry.CanImport)
            {
                throw;
            }

            return new VismaServicesImportResult(VismaServicesImportStatus.Blocked, retry);
        }

        return new VismaServicesImportResult(
            VismaServicesImportStatus.Ok,
            response with { ImportBatchId = batchId });
    }

    private static async Task<UploadedFile> ReadFileAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken)
    {
        var name = Path.GetFileName(fileName);

        if (!AllowedExtensions.Contains(Path.GetExtension(name).ToLowerInvariant()))
        {
            throw new VismaFileFormatException("Endast .xlsx- och .xls-filer stöds.");
        }

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);

        if (buffer.Length == 0)
        {
            throw new VismaFileFormatException("Filen är tom.");
        }

        if (buffer.Length > MaxFileSize)
        {
            throw new VismaFileFormatException("Filen är större än 10 MB.");
        }

        var bytes = buffer.ToArray();

        return new UploadedFile(name, bytes, Convert.ToHexStringLower(SHA256.HashData(bytes)));
    }

    private async Task<VismaServicesImportResponse> AnalyzeAsync(UploadedFile file, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(file.Content);
        var parsed = VismaServicesParser.Parse(stream);

        var previousImport = await context.ImportBatchFiles
            .AsNoTracking()
            .Where(batchFile => batchFile.FileHash == file.Hash)
            .Select(batchFile => new VismaServicesPreviousImportResponse(
                batchFile.ImportBatch.CreatedAt,
                batchFile.ImportBatch.ImportedByNavigation.FirstName + " " + batchFile.ImportBatch.ImportedByNavigation.LastName))
            .FirstOrDefaultAsync(cancellationToken);

        var categoryNamesByAccount = await context.AccountCategoryMappings
            .AsNoTracking()
            .Select(mapping => new { mapping.AccountNo, CategoryName = mapping.ServiceCategory.Name })
            .ToDictionaryAsync(mapping => mapping.AccountNo, mapping => mapping.CategoryName, cancellationToken);

        // The report also lists accounts that only had an amount last year. They are 0 and there is nothing to save.
        // Costs are negative in the report, so the sign is flipped.
        var accountsWithAmount = parsed.Accounts.Where(account => account.Amount != 0).ToList();

        var accountsToImport = accountsWithAmount
            .Where(account => categoryNamesByAccount.ContainsKey(account.Number))
            .Select(account => new VismaServicesAccountResponse(
                account.Number, account.Name, categoryNamesByAccount[account.Number], -account.Amount))
            .ToList();

        var unmappedAccounts = accountsWithAmount
            .Where(account => !categoryNamesByAccount.ContainsKey(account.Number) && CanBeService(account.Number))
            .Select(account => new VismaServicesUnmappedAccountResponse(account.Number, account.Name, -account.Amount))
            .ToList();

        // For a file that has been imported before, every account is registered by that import.
        // FileAlreadyImported already says so.
        var conflicts = previousImport is null
            ? await FindConflictsAsync(
                accountsToImport.Select(account => account.AccountNo).ToList(),
                parsed.PeriodFrom,
                parsed.PeriodTo,
                cancellationToken)
            : [];

        var blockers = new List<string>();

        if (previousImport is not null)
        {
            blockers.Add(VismaServicesBlockers.FileAlreadyImported);
        }

        if (parsed.Issues.Count > 0)
        {
            blockers.Add(VismaServicesBlockers.ReconciliationFailed);
        }

        if (parsed.ResultUnit != WholeCompany)
        {
            blockers.Add(VismaServicesBlockers.PartialCompany);
        }

        // Purchased services are only reported in a year that their whole period is in,
        // so a period that spans two years would not be reported at all.
        if (parsed.PeriodFrom.Year != parsed.PeriodTo.Year)
        {
            blockers.Add(VismaServicesBlockers.PeriodSpansYears);
        }

        if (conflicts.Count > 0)
        {
            blockers.Add(VismaServicesBlockers.AccountsAlreadyRegistered);
        }

        if (accountsToImport.Count == 0)
        {
            blockers.Add(VismaServicesBlockers.NothingToImport);
        }

        var warnings = new List<string>();

        if (parsed.IsPreliminary)
        {
            warnings.Add(VismaServicesWarnings.PreliminaryReport);
        }

        if (parsed.PrintedAt is DateTime printedAt && DateOnly.FromDateTime(printedAt) <= parsed.PeriodTo)
        {
            warnings.Add(VismaServicesWarnings.PeriodNotEnded);
        }

        return new VismaServicesImportResponse
        {
            FileName = file.Name,
            Company = parsed.Company,
            ResultUnit = parsed.ResultUnit,
            PeriodFrom = parsed.PeriodFrom,
            PeriodTo = parsed.PeriodTo,
            IsPreliminary = parsed.IsPreliminary,
            CanImport = blockers.Count == 0,
            Blockers = blockers,
            Warnings = warnings,
            Issues = parsed.Issues
                .Select(issue => new VismaServicesIssueResponse(issue.RowNumber, issue.Code))
                .ToList(),
            PreviousImport = previousImport,
            Accounts = accountsToImport,
            TotalSek = accountsToImport.Sum(account => account.AmountSek),
            UnmappedAccounts = unmappedAccounts,
            Conflicts = conflicts
        };
    }

    /// <summary>
    /// Finds costs that are already registered on the accounts within the period, since importing them again would count
    /// them twice. They can come from an earlier resultatrapport, a huvudbok or have been registered by hand.
    /// Registrations of 0 kr are ignored. They add nothing, and since a registration can't be deleted,
    /// changing it to 0 is how one that was made by hand is cleared.
    /// </summary>
    private async Task<List<VismaServicesConflictResponse>> FindConflictsAsync(
        List<string> accountNumbers,
        DateOnly periodFrom,
        DateOnly periodTo,
        CancellationToken cancellationToken)
    {
        var services = await context.PurchasedServices
            .AsNoTracking()
            .Where(service => accountNumbers.Contains(service.AccountNo)
                && service.AmountSek != 0
                && service.Report.PeriodFrom <= periodTo
                && service.Report.PeriodTo >= periodFrom)
            .Select(service => new VismaServicesConflictResponse(
                service.AccountNo,
                VismaServicesConflictTypes.Service,
                service.Report.PeriodFrom,
                service.Report.PeriodTo,
                service.Report.ImportBatchId != null))
            .ToListAsync(cancellationToken);

        // Goods are one row per invoice, so they are shown as one line per account.
        var goods = await context.PurchasedGoods
            .AsNoTracking()
            .Where(good => good.AccountNo != null
                && accountNumbers.Contains(good.AccountNo)
                && good.Value != 0
                && good.TransactionDate >= periodFrom
                && good.TransactionDate <= periodTo)
            .GroupBy(good => new { good.AccountNo, IsImported = good.ImportBatchId != null })
            .Select(group => new VismaServicesConflictResponse(
                group.Key.AccountNo!,
                VismaServicesConflictTypes.Good,
                group.Min(good => good.TransactionDate),
                group.Max(good => good.TransactionDate),
                group.Key.IsImported))
            .ToListAsync(cancellationToken);

        return services.Concat(goods)
            .OrderBy(conflict => conflict.AccountNo)
            .ThenBy(conflict => conflict.PeriodFrom)
            .ToList();
    }

    // The unmapped accounts are listed so that a new service account is noticed. Income (3xxx), payroll (70xx-75xx),
    // depreciation and interest (78xx, 8xxx) are never purchases, so listing them would only hide the ones to look at.
    private static bool CanBeService(string accountNo) =>
        accountNo[0] is '4' or '5' or '6' || accountNo.StartsWith("76");

    private Guid AddBatch(UploadedFile file, VismaServicesImportResponse response, Guid importedBy)
    {
        var batch = new ImportBatch
        {
            Id = Guid.NewGuid(),
            Source = Source,
            ImportedBy = importedBy,
            CreatedAt = DateTime.UtcNow
        };

        batch.ImportBatchFiles.Add(new ImportBatchFile
        {
            Id = Guid.NewGuid(),
            Name = file.Name,
            FileHash = file.Hash
        });

        var report = new ServiceSpendReport
        {
            Id = Guid.NewGuid(),
            PeriodFrom = response.PeriodFrom,
            PeriodTo = response.PeriodTo
        };

        foreach (var account in response.Accounts)
        {
            report.PurchasedServices.Add(new PurchasedService
            {
                AccountNo = account.AccountNo,
                AmountSek = account.AmountSek,
                MeasurementQuality = "measured"
            });
        }

        batch.ServiceSpendReport = report;
        context.ImportBatches.Add(batch);

        return batch.Id;
    }

    private sealed record UploadedFile(string Name, byte[] Content, string Hash);
}
