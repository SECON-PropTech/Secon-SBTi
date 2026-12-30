using System.ComponentModel.DataAnnotations;

namespace SeconSbtiBackend.DTOs;

public record VehicleUsageRequest
{
    [Required(ErrorMessage = "Ange ett registreringsnummer.")]
    [StringLength(20, ErrorMessage = "Registreringsnumret får vara högst 20 tecken.")]
    public string? RegistrationNumber { get; init; }

    [Required(ErrorMessage = "Välj ett drivmedel.")]
    [AllowedValues("Bensin", "Bensinhybrid", "Biogas", "Diesel", "Dieselhybrid", "El", "E85",
        "Fordonsgas", "HVO", "Hybrid", "RME", "Övrigt", ErrorMessage = "Välj ett giltigt drivmedel.")]
    public string? FuelType { get; init; }

    [AllowedValues(null, "Förnybar ospec.", "Ospecificerat", "Vattenkraft", "Vindkraft", "Solel",
        "Kärnkraft", "Övrigt", ErrorMessage = "Välj ett giltigt ursprung för el.")]
    public string? EnergyOrigin { get; init; }

    [Required(ErrorMessage = "Ange ett datum.")]
    [Range(typeof(DateOnly), "2000-01-01", "2100-12-31",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Ange ett datum med ett år mellan 2000 och 2100.")]
    public DateOnly? Date { get; init; }

    // Nullable so that a missing value is not treated as zero.
    [Required(ErrorMessage = "Ange en mängd.")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Ange en giltig mängd som är noll eller större.")]
    public decimal? Value { get; init; }

    [Required(ErrorMessage = "Välj en enhet.")]
    [AllowedValues("liter", "kWh", ErrorMessage = "Välj liter eller kWh.")]
    public string? Unit { get; init; }

    [Required(ErrorMessage = "Ange om mängden är uppmätt eller uppskattad.")]
    [AllowedValues("measured", "estimated", ErrorMessage = "Välj uppmätt eller uppskattat.")]
    public string? MeasurementQuality { get; init; }

    [StringLength(2000, ErrorMessage = "Kommentaren får vara högst 2 000 tecken.")]
    public string? Comment { get; init; }

    [AllowedValues(null, "okq8", "autoplan", ErrorMessage = "Välj OKQ8 eller Autoplan.")]
    public string? SourceSystem { get; init; }
}

public record VehicleUsageResponse(
    Guid Id,
    string? RegistrationNumber,
    string FuelType,
    string? EnergyOrigin,
    DateOnly Date,
    decimal Value,
    string Unit,
    string MeasurementQuality,
    string? Comment,
    string? SourceSystem);
