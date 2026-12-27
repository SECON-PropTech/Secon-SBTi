using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Controllers;

[ApiController]
[Authorize]
[Route("api/vehicle-usage")]
public class VehicleUsageController(ApplicationDbContext dbContext) : ControllerBase
{
    [HasPermission(Permission.ReadVehicles)]
    [HttpGet]
    public async Task<IReadOnlyList<VehicleUsageResponse>> GetByYear(
        [FromQuery, BindRequired, Range(2000, 2100, ErrorMessage = "Ange ett år mellan 2000 och 2100.")] int year)
    {
        var periodStart = new DateOnly(year, 1, 1);
        var nextPeriodStart = periodStart.AddYears(1);

        return await dbContext.VehicleUsages
            .Where(usage => usage.Date >= periodStart && usage.Date < nextPeriodStart)
            .OrderBy(usage => usage.Date)
            .ThenBy(usage => usage.Id)
            .Select(usage => new VehicleUsageResponse(
                usage.Id, usage.RegistrationNumber, usage.FuelType, usage.EnergyOrigin,
                usage.Date, usage.Value, usage.Unit, usage.MeasurementQuality,
                usage.Comment, usage.SourceSystem))
            .ToListAsync();
    }

    [HasPermission(Permission.WriteVehicles)]
    [HttpPost]
    public async Task<IActionResult> Create(VehicleUsageRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var createdBy) || createdBy == Guid.Empty)
        {
            return Unauthorized(new { message = "Din inloggning kunde inte verifieras. Logga in igen." });
        }

        // Match the registration number normalization used by VehiclesController.
        var registrationNumber = string.Concat((request.RegistrationNumber ?? "").Where(char.IsLetterOrDigit))
            .ToUpperInvariant();
        if (registrationNumber == "")
        {
            return this.FieldValidationProblem("registrationNumber", "Ange ett registreringsnummer.");
        }

        if (!await dbContext.Vehicles.AnyAsync(vehicle => vehicle.RegistrationNumber == registrationNumber))
        {
            return this.FieldValidationProblem("registrationNumber", "Fordonet finns inte.");
        }

        var isElectricity = request.FuelType == "El";
        if (request.Unit != (isElectricity ? "kWh" : "liter"))
        {
            return this.FieldValidationProblem("unit", "Ange kWh för el och liter för övriga drivmedel.");
        }

        if (!isElectricity && request.EnergyOrigin is not null)
        {
            return this.FieldValidationProblem("energyOrigin", "Ursprung anges endast för el.");
        }

        var usage = new VehicleUsage
        {
            RegistrationNumber = registrationNumber,
            FuelType = request.FuelType!,
            EnergyOrigin = isElectricity ? request.EnergyOrigin ?? "Ospecificerat" : null,
            Date = request.Date!.Value,
            Value = request.Value!.Value,
            Unit = request.Unit!,
            MeasurementQuality = request.MeasurementQuality!,
            Comment = request.Comment,
            SourceSystem = request.SourceSystem,
            CreatedBy = createdBy
        };

        dbContext.VehicleUsages.Add(usage);
        await dbContext.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, new { usage.Id });
    }
}
