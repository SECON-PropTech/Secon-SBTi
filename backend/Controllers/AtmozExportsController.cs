using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;

namespace SeconSbtiBackend.Controllers;

/// <summary>
/// Rows that the user copies from the website and pastes into the Atmoz collection file.
/// </summary>
[ApiController]
[Authorize]
[Route("api/scope31/atmoz-export")]
public sealed class AtmozExportsController(IAtmozExportService service) : ControllerBase
{
    // Scope permission checks remain paused during testing, as in PurchasedGoodsController (#132).
    // [HasPermission(Permission.ReadPurchasedGoodsAndServices)]
    [HttpGet("goods")]
    [ProducesResponseType(typeof(AtmozPurchasedGoodsExportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public Task<AtmozPurchasedGoodsExportResponse> GetPurchasedGoods(
        [FromQuery, BindRequired, Range(1, 9999, ErrorMessage = "Ange ett år mellan 1 och 9999.")] int year,
        CancellationToken cancellationToken) => service.GetPurchasedGoodsAsync(year, cancellationToken);
}
