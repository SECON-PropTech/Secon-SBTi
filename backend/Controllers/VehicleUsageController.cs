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

        var usage = new VehicleUsage { CreatedBy = createdBy };
        var validationError = await ApplyRequest(usage, request);
        if (validationError is not null)
        {
            return validationError;
        }

        dbContext.VehicleUsages.Add(usage);
        await dbContext.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, new { usage.Id });
    }

    [HasPermission(Permission.WriteVehicles)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, VehicleUsageRequest request)
    {
        var usage = await dbContext.VehicleUsages.FirstOrDefaultAsync(row => row.Id == id);
        if (usage is null)
        {
            return NotFound();
        }

        var validationError = await ApplyRequest(usage, request);
        if (validationError is not null)
        {
            return validationError;
        }

        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    [HasPermission(Permission.WriteVehicles)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var usage = await dbContext.VehicleUsages.FirstOrDefaultAsync(row => row.Id == id);
        if (usage is null)
        {
            return NotFound();
        }

        dbContext.VehicleUsages.Remove(usage);
        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    private async Task<ActionResult?> ApplyRequest(VehicleUsage usage, VehicleUsageRequest request)
    {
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

        usage.RegistrationNumber = registrationNumber;
        usage.FuelType = request.FuelType!;
        usage.EnergyOrigin = isElectricity ? request.EnergyOrigin ?? "Ospecificerat" : null;
        usage.Date = request.Date!.Value;
        usage.Value = request.Value!.Value;
        usage.Unit = request.Unit!;
        usage.MeasurementQuality = request.MeasurementQuality!;
        usage.Comment = request.Comment;
        usage.SourceSystem = request.SourceSystem;

        return null;
    }
}
