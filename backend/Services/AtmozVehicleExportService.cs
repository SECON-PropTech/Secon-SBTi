using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Services;

public sealed class AtmozVehicleExportService(ApplicationDbContext dbContext) : IAtmozVehicleExportService
{
    private static readonly StringComparer SwedishOrder =
        StringComparer.Create(CultureInfo.GetCultureInfo("sv-SE"), ignoreCase: true);

    public async Task<AtmozVehicleExportResponse> GetVehiclesAsync(int year, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(year, 2000);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(year, 2100);
        var periodStart = new DateOnly(year, 1, 1);
        var nextPeriodStart = periodStart.AddYears(1);

        var usages = await dbContext.VehicleUsages
            .Where(usage => usage.Date >= periodStart && usage.Date < nextPeriodStart)
            .OrderBy(usage => usage.Date)
            .ThenBy(usage => usage.Id)
            .Select(usage => new
            {
                usage.RegistrationNumber,
                VehicleType = usage.RegistrationNumberNavigation == null ? null : usage.RegistrationNumberNavigation.VehicleType,
                usage.SourceSystem, usage.FuelType, usage.EnergyOrigin, usage.Value,
                usage.Unit, usage.MeasurementQuality, usage.Comment
            })
            .ToListAsync(cancellationToken);

        // Keep sources and incompatible activity data separate even for the same vehicle.
        var rows = usages.GroupBy(usage => new VehicleGroup(
                usage.RegistrationNumber is null ? null
                    : string.Concat(usage.RegistrationNumber.Where(character => !char.IsWhiteSpace(character))).ToUpperInvariant(),
                usage.VehicleType, Clean(usage.SourceSystem), usage.FuelType,
                usage.EnergyOrigin, usage.Unit, usage.MeasurementQuality))
            .Select(group =>
            {
                var comments = group.Select(usage => Clean(usage.Comment)).OfType<string>().Distinct().ToList();
                return new AtmozVehicleRow(
                    OrgLevel1: "Secon",
                    OrgLevel2: ExcelText.Escape(group.Key.RegistrationNumber),
                    // Same source column as Secon's 2025 file; a missing source stays empty.
                    OrgLevel3: ExcelText.Escape(group.Key.SourceSystem switch
                    {
                        "okq8" => "OK-Q8", "autoplan" => "Autoplan", _ => group.Key.SourceSystem
                    }),
                    Country: "Sverige",
                    VehicleType: ExcelText.Escape(group.Key.VehicleType),
                    FuelType: ExcelText.Escape(group.Key.FuelType),
                    EnergyOrigin: ExcelText.Escape(group.Key.EnergyOrigin),
                    ActivityData: group.Sum(usage => usage.Value),
                    Unit: ExcelText.Escape(group.Key.Unit),
                    MeasuredOrEstimated: group.Key.MeasurementQuality switch
                    {
                        "measured" => "Uppmätt", "estimated" => "Uppskattat", _ => group.Key.MeasurementQuality
                    },
                    Comment: ExcelText.Escape(comments.Count == 0 ? null : string.Join("; ", comments)));
            })
            .OrderBy(row => row.OrgLevel2, SwedishOrder)
            .ThenBy(row => row.OrgLevel3, SwedishOrder)
            .ThenBy(row => row.VehicleType, SwedishOrder)
            .ThenBy(row => row.FuelType, SwedishOrder)
            .ThenBy(row => row.Unit, SwedishOrder)
            .ThenBy(row => row.EnergyOrigin, SwedishOrder)
            .ThenBy(row => row.MeasuredOrEstimated, SwedishOrder)
            .ToList();

        return new(year, rows);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record VehicleGroup(string? RegistrationNumber, string? VehicleType, string? SourceSystem,
        string FuelType, string? EnergyOrigin, string Unit, string MeasurementQuality);
}
