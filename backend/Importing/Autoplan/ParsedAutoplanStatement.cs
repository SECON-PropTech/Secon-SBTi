namespace SeconSbtiBackend.Importing.Autoplan;

/// <summary>
/// One vehicle's statement from an Autoplan PDF.
/// Keeps invoice and source-position information for preview and import.
/// </summary>
public sealed record ParsedAutoplanStatement(
    int PageNumber,
    string InvoiceNumber,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    string RegistrationNumber,
    string Model,
    decimal TotalLiters,
    IReadOnlyList<ParsedAutoplanFueling> Fuelings)
{
    public decimal ParsedLiters => Fuelings.Sum(fueling => fueling.Liters);

    public bool IsReconciled =>
        Math.Abs(ParsedLiters - TotalLiters) <= 0.01m;
}

/// <summary>
/// One fueling, using the original cost code and quantity from the PDF.
/// The fueling date can be earlier than the statement period.
/// </summary>
public sealed record ParsedAutoplanFueling(
    int RowNumber,
    DateOnly Date,
    string RegistrationNumber,
    string? Station,
    string FuelCode,
    decimal Liters);