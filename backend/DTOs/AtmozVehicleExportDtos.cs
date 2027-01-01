namespace SeconSbtiBackend.DTOs;

/// <summary>
/// Columns B–L in Atmoz's "Scope 1 & 2 - Fordon" sheet, in paste order.
/// </summary>
public sealed record AtmozVehicleRow(
    string OrgLevel1,
    string? OrgLevel2,
    string? OrgLevel3,
    string Country,
    string? VehicleType,
    string FuelType,
    string? EnergyOrigin,
    decimal ActivityData,
    string Unit,
    string MeasuredOrEstimated,
    string? Comment);

public sealed record AtmozVehicleExportResponse(int Year, List<AtmozVehicleRow> Rows);
