using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.DTOs.Scope312;
using SeconSbtiBackend.Interfaces;

namespace SeconSbtiBackend.Controllers;

[ApiController]
[Route("api/scope312/atmoz-export")]
[HasPermission(Permission.ReadSoldProductEndOfLife)]
public sealed class AtmozScope312ExportsController(
    IAtmozScope312ExportService service) : ControllerBase
{
    /// <summary>
    /// Returns annual rows for the Scope 3.12 tab in the Atmoz collection file.
    /// </summary>
    [HttpGet("products")]
    [ProducesResponseType(
        typeof(AtmozScope312ExportResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<AtmozScope312ExportResponse> GetProducts(
        [FromQuery, BindRequired,
         Range(2000, 2100,
             ErrorMessage = "Ange ett år mellan 2000 och 2100.")]
        int year,
        CancellationToken cancellationToken)
    {
        return service.GetProductsAsync(year, cancellationToken);
    }
}