namespace SeconSbtiBackend.Importing.VismaServices;

public record VismaServicesImportResponse
{
    public required string FileName { get; init; }
    public string? Company { get; init; }
    public string? ResultUnit { get; init; }
    public DateOnly PeriodFrom { get; init; }
    public DateOnly PeriodTo { get; init; }
    public bool IsPreliminary { get; init; }
    public bool CanImport { get; init; }
    public required List<string> Blockers { get; init; }
    public required List<string> Warnings { get; init; }
    public required List<VismaServicesIssueResponse> Issues { get; init; }
    public VismaServicesPreviousImportResponse? PreviousImport { get; init; }

    /// <summary>
    /// What is saved: the accounts in the report that are mapped to a service category.
    /// </summary>
    public required List<VismaServicesAccountResponse> Accounts { get; init; }

    public decimal TotalSek { get; init; }

    /// <summary>
    /// Cost accounts in the report without a service category. They are not saved.
    /// </summary>
    public required List<VismaServicesUnmappedAccountResponse> UnmappedAccounts { get; init; }

    /// <summary>
    /// Costs that are already registered on the same accounts for the same time.
    /// </summary>
    public required List<VismaServicesConflictResponse> Conflicts { get; init; }

    public Guid? ImportBatchId { get; init; }
}

public record VismaServicesIssueResponse(int RowNumber, string Code);

public record VismaServicesPreviousImportResponse(DateTime ImportedAt, string ImportedBy);

/// <param name="AmountSek">The cost as a positive amount. Negative if the account has a net credit for the period.</param>
public record VismaServicesAccountResponse(string AccountNo, string Name, string ServiceCategoryName, decimal AmountSek);

public record VismaServicesUnmappedAccountResponse(string AccountNo, string Name, decimal AmountSek);

/// <param name="Type">"service" or "good", see <see cref="VismaServicesConflictTypes"/>.</param>
/// <param name="IsImported">True if an import saved it, so it can be reverted. False if it was registered by hand.</param>
public record VismaServicesConflictResponse(
    string AccountNo,
    string Type,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    bool IsImported);

public static class VismaServicesConflictTypes
{
    public const string Service = "service";
    public const string Good = "good";
}

public static class VismaServicesBlockers
{
    public const string FileAlreadyImported = "FileAlreadyImported";
    public const string ReconciliationFailed = "ReconciliationFailed";
    public const string PartialCompany = "PartialCompany";
    public const string PeriodSpansYears = "PeriodSpansYears";
    public const string AccountsAlreadyRegistered = "AccountsAlreadyRegistered";
    public const string NothingToImport = "NothingToImport";
}

public static class VismaServicesWarnings
{
    public const string PreliminaryReport = "PreliminaryReport";
    public const string PeriodNotEnded = "PeriodNotEnded";
}
