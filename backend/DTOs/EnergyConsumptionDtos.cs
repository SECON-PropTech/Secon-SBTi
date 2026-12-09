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
