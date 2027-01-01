using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;

namespace SeconSbtiBackend.Controllers;

[ApiController]
[Authorize]
[Route("api/vehicles/atmoz-export")]
public sealed class AtmozVehicleExportsController(IAtmozVehicleExportService service) : ControllerBase
{
    [HasPermission(Permission.ReadVehicles)]
    [HttpGet]
    [ProducesResponseType(typeof(AtmozVehicleExportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<AtmozVehicleExportResponse> GetVehicles(
        [FromQuery, BindRequired, Range(2000, 2100, ErrorMessage = "Ange ett år mellan 2000 och 2100.")] int year,
        CancellationToken cancellationToken) => service.GetVehiclesAsync(year, cancellationToken);
}
