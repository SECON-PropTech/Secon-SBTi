using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SeconSbtiBackend.DTOs;

/// <summary>
/// Request body for POST /api/vehicles.
/// </summary>
public record CreateVehicleRequest
{
    [StringLength(20, ErrorMessage = "Registreringsnumret får vara högst 20 tecken.")]
    public string? RegistrationNumber { get; init; }

    /// <summary>
    /// Optional. Null means "not set".
    /// </summary>
    [AllowedValues(null, "Bil", "Skåpbil", "Buss", "Lastbil", "Grävmaskin",
        ErrorMessage = "Välj Bil, Skåpbil, Buss, Lastbil eller Grävmaskin.")]
    public string? VehicleType { get; init; }
}

public record UpdateVehicleTypeRequest
{
    // Null clears the type; omitting the field must not clear it by accident.
    [JsonRequired]
    [AllowedValues(null, "Bil", "Skåpbil", "Buss", "Lastbil", "Grävmaskin",
        ErrorMessage = "Välj Bil, Skåpbil, Buss, Lastbil eller Grävmaskin.")]
    public string? VehicleType { get; init; }
}

/// <summary>
/// One vehicle, for GET and POST /api/vehicles. Null vehicle type means "not set".
/// </summary>
public record VehicleResponse(string RegistrationNumber, string? VehicleType);
