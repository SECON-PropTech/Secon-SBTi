namespace SeconSbtiBackend.DTOs;

/// <summary>
/// One vehicle, for GET /api/vehicles. Null vehicle type means "not set".
/// </summary>
public record VehicleResponse(string RegistrationNumber, string? VehicleType);
