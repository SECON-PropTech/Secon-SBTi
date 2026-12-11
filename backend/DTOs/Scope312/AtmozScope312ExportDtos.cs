namespace SeconSbtiBackend.DTOs.Scope312;

/// <summary>
/// Columns B–K on the Atmoz tab "3.12 Slutbehandling sålda prod.".
/// </summary>
public sealed record AtmozScope312Row(
    string OrgLevel1,
    string? OrgLevel2,
    string? OrgLevel3,
    string? Country,
    string ProductType,
    string WasteType,
    string WasteTreatment,
    decimal WeightKg,
    string MeasuredOrEstimated,
    string? Comment);

public sealed record AtmozScope312ExportResponse(
    int Year,
    List<AtmozScope312Row> Rows,
    List<string> ProductsWithoutMaterials)
{
    public decimal TotalWeightKg => Rows.Sum(row => row.WeightKg);
}