using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Controllers;

/// <summary>
/// Vehicles, identified by their registration number (FK-S.02.1).
/// </summary>
[ApiController]
[Authorize]
[Route("api/vehicles")]
public class VehiclesController(ApplicationDbContext dbContext) : ControllerBase
{
    /// <summary>
    /// All vehicles, sorted by registration number.
    /// </summary>
    [HasPermission(Permission.ReadVehicles)]
    [HttpGet]
    public async Task<IReadOnlyList<VehicleResponse>> GetAll()
    {
        return await dbContext.Vehicles
            .OrderBy(vehicle => vehicle.RegistrationNumber)
            .Select(vehicle => new VehicleResponse(vehicle.RegistrationNumber, vehicle.VehicleType))
            .ToListAsync();
    }

    /// <summary>
    /// Registers a vehicle. 201 with the saved vehicle, 400 if the registration number is missing,
    /// too long or already registered, or the vehicle type is unknown.
    /// </summary>
    [HasPermission(Permission.WriteVehicles)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateVehicleRequest request)
    {
        var registrationNumber = NormalizeRegistrationNumber(request.RegistrationNumber);

        // Checked here and not with [Required], since a lone "-" is also empty once cleaned.
        if (registrationNumber == "")
        {
            return this.FieldValidationProblem("registrationNumber", "Ange ett registreringsnummer.");
        }

        dbContext.Vehicles.Add(new Vehicle
        {
            RegistrationNumber = registrationNumber,
            VehicleType = request.VehicleType
        });

        // The registration number is the primary key, so the database stops duplicates.
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return this.FieldValidationProblem("registrationNumber", "Registreringsnumret är redan registrerat.");
        }

        return StatusCode(
            StatusCodes.Status201Created,
            new VehicleResponse(registrationNumber, request.VehicleType));
    }

    [HasPermission(Permission.WriteVehicles)]
    [HttpPut("{registrationNumber}/type")]
    public async Task<IActionResult> UpdateType(string registrationNumber, UpdateVehicleTypeRequest request)
    {
        var normalized = NormalizeRegistrationNumber(registrationNumber);
        var vehicle = await dbContext.Vehicles.FirstOrDefaultAsync(row => row.RegistrationNumber == normalized);
        if (vehicle is null)
        {
            return this.FieldValidationProblem("registrationNumber", "Fordonet finns inte.");
        }

        vehicle.VehicleType = request.VehicleType;
        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    // The same vehicle must always get the same number: "abc 123", "ABC-123" and "ABC123" are one vehicle.
    internal static string NormalizeRegistrationNumber(string? registrationNumber) =>
        string.Concat((registrationNumber ?? "").Where(char.IsLetterOrDigit)).ToUpperInvariant();
}
