namespace SeconSbtiBackend.Importing.VismaGoods;

public record VismaGoodsImportResponse
{
    public required string FileName { get; init; }
    public string? Company { get; init; }
    public DateOnly? PeriodFrom { get; init; }
    public DateOnly? PeriodTo { get; init; }
    public bool IsPreliminary { get; init; }
    public required List<VismaGoodsAccountResponse> Accounts { get; init; }
    public bool CanImport { get; init; }
    public required List<string> Blockers { get; init; }
    public required List<string> Warnings { get; init; }
    public required List<VismaGoodsIssueResponse> Issues { get; init; }
    public VismaGoodsPreviousImportResponse? PreviousImport { get; init; }
    public required VismaGoodsRowsSummary ToImport { get; init; }
    public required VismaGoodsRowsSummary AlreadyImported { get; init; }
    public required VismaGoodsRowsSummary WithoutSupplier { get; init; }
    public List<string> AccountsWithServices { get; init; } = [];
    public required List<string> NewSuppliers { get; init; }
    public required List<VismaGoodsRowResponse> RowsWithoutSupplier { get; init; }
    public Guid? ImportBatchId { get; init; }
}

public record VismaGoodsAccountResponse(string Number, string Name);

public record VismaGoodsIssueResponse(int RowNumber, string Code);

public record VismaGoodsPreviousImportResponse(DateTime ImportedAt, string ImportedBy);

public record VismaGoodsRowsSummary(int Count, decimal NetSek);

public record VismaGoodsRowResponse(int RowNumber, string Account, string Voucher, DateOnly Date, string Text, decimal NetSek);

public static class VismaGoodsBlockers
{
    public const string FileAlreadyImported = "FileAlreadyImported";
    public const string ReconciliationFailed = "ReconciliationFailed";
    public const string DuplicateInvoiceNumber = "DuplicateInvoiceNumber";
    public const string AccountsAlreadyRegisteredAsServices = "AccountsAlreadyRegisteredAsServices";
    public const string NothingToImport = "NothingToImport";
}

public static class VismaGoodsWarnings
{
    public const string PreliminaryReport = "PreliminaryReport";
    public const string RowsWithoutSupplier = "RowsWithoutSupplier";
}
