namespace SeconSbtiBackend.Importing.Autoplan;

/// <summary>
/// Preview of one uploaded Autoplan PDF.
/// Statement periods and actual fueling dates are kept separate.
/// </summary>
public sealed record AutoplanImportResponse(
    string FileName,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    DateOnly? FuelingDateFrom,
    DateOnly? FuelingDateTo,
    IReadOnlyList<ParsedAutoplanStatement> Statements,
    IReadOnlyList<AutoplanPreviewIssue> Issues)
{
    public string Source => "autoplan";

    public int StatementCount => Statements.Count;

    public int VehicleCount => Statements
        .Select(statement => statement.RegistrationNumber)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Count();

    public int FuelingCount => Statements
        .Sum(statement => statement.Fuelings.Count);

    public decimal TotalLiters => Statements
        .Sum(statement => statement.ParsedLiters);

    public decimal StatementTotalLiters => Statements
        .Sum(statement => statement.TotalLiters);

    public bool IsReconciled => Statements
        .All(statement => statement.IsReconciled);
}

public sealed record AutoplanPreviewIssue(
    int PageNumber,
    string Code,
    string Message);

public static class AutoplanPreviewIssueCodes
{
    public const string TotalMismatch = "TotalMismatch";
}