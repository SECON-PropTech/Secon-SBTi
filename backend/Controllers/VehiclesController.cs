using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;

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
}
