using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Services;

namespace SeconSbtiBackend.Controllers;

[ApiController]
[Authorize]
[Route("api/scope31/annual-report")]
public sealed class AnnualPurchaseReportsController(AnnualPurchaseReportService service) : ControllerBase
{
    // Scope permission checks remain paused during testing, as in PurchasedGoodsController (#132).
    [HttpGet]
    public Task<AnnualPurchaseReportResponse> Get(
        [FromQuery, BindRequired, Range(1, 9999, ErrorMessage = "Ange ett år mellan 1 och 9999.")] int year,
        CancellationToken cancellationToken,
        [FromQuery, Range(1, 12, ErrorMessage = "Ange en månad mellan 1 och 12.")] int? month = null)
        => service.GetAsync(year, cancellationToken, month);
}
