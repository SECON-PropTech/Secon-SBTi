namespace SeconSbtiBackend.DTOs;

/// <summary>
/// One sold product in the scope 3.11 report (FK-S.05).
/// </summary>
public record EnergyProductRow(
    Guid ProductId,
    string? ArticleNo,
    string Name,
    Guid? GroupId,
    string? GroupName,
    decimal Quantity,
    decimal? KwhPerYear,
    decimal? LifetimeYears,
    string MeasurementQuality,
    string? Comment,
    decimal? ActivityKwh,
    IReadOnlyList<string> Missing);


/// <summary>
/// Totals for one product group. Products without a group end up in "Ingen grupp".
/// </summary>
public record EnergyGroupSummary(
    Guid? GroupId,
    string GroupName,
    decimal ActivityKwh,
    decimal SharePercent,
    int ProductCount,
    int IncompleteCount);


/// <summary>
/// Response for GET /api/scope311: totals per group and one row per product sold in the selected period.
/// </summary>
public record EnergyConsumptionResponse(
    int Year,
    decimal TotalActivityKwh,
    IReadOnlyList<EnergyGroupSummary> Groups,
    IReadOnlyList<EnergyProductRow> Products)
{
    public int? Month { get; init; }

    public DateOnly PeriodFrom => new(Year, Month ?? 1, 1);

    public DateOnly PeriodTo => new(
        Year, Month ?? 12, DateTime.DaysInMonth(Year, Month ?? 12));
}

/// <summary>
/// Columns B–K on the Atmoz tab "3.11 Användning av sålda prod.", in order.
/// Values use the file's own words so the row can be pasted as it is.
/// </summary>
public record AtmozScope311Row(
    string OrgLevel1,           // B  Org. nivå 1
    string? OrgLevel2,          // C  Org. nivå 2
    string? OrgLevel3,          // D  Org. nivå 3
    string? Country,            // E  Land
    string ProductType,         // F  Typ av produkt (product group)
    string Usage,               // G  Användning
    decimal ActivityData,       // H  Aktivitetsdata
    string Unit,                // I  Enhet
    string MeasuredOrEstimated, // J  Uppmätt/ uppskattat?
    string? Comment);           // K  Kommentar

/// <summary>
/// Response for GET /api/scope311/atmoz-export/products: one calendar year, ready to paste from B15.
/// IncompleteProducts were sold that year but are left out of Rows until their missing fields are filled in.
/// </summary>
public record AtmozScope311ExportResponse(
    int Year,
    IReadOnlyList<AtmozScope311Row> Rows,
    IReadOnlyList<EnergyProductRow> IncompleteProducts)
{
    public decimal TotalActivityKwh => Rows.Sum(row => row.ActivityData);
}
