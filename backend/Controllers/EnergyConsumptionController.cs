using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Calculations;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;

namespace SeconSbtiBackend.Controllers;

/// <summary>
/// Scope 3.11, use of sold products (FK-S.05).
/// </summary>
[ApiController]
[Authorize]
[Route("api/scope311")]
public class EnergyConsumptionController(ApplicationDbContext dbContext) : ControllerBase
{
    /// <summary>
    /// Report for one calendar year or month, based on the products sold in that period.
    /// An invalid year or month, or no year at all, gives 400 Bad Request.
    /// </summary>
    [HasPermission(Permission.ReadSoldProductUsage)]
    [HttpGet]
    public async Task<EnergyConsumptionResponse> GetEnergyConsumption(
        [FromQuery, BindRequired, Range(2000, 2100, ErrorMessage = "Ange ett år mellan 2000 och 2100.")] int year,
        [FromQuery, Range(1, 12, ErrorMessage = "Ange en månad mellan 1 och 12.")] int? month = null)
    {
        var periodStart = new DateOnly(year, month ?? 1, 1);
        var nextPeriodStart = month.HasValue
            ? periodStart.AddMonths(1)
            : periodStart.AddYears(1);

        var productsSoldInPeriod = await dbContext.SoldProducts
            .Include(product => product.Group)
            .Where(product => product.MobigoMaterialLines
                .Any(materialLine => materialLine.Date >= periodStart && materialLine.Date < nextPeriodStart))
            .Select(product => new
            {
                Product = product,
                Quantity = product.MobigoMaterialLines
                    .Where(materialLine => materialLine.Date >= periodStart && materialLine.Date < nextPeriodStart)
                    .Sum(materialLine => materialLine.Quantity)
            })
            .ToListAsync();

        var soldProducts = productsSoldInPeriod
            .Select(soldProduct => (soldProduct.Product, soldProduct.Quantity))
            .ToList();

        var report = EnergyConsumptionCalculator.BuildReport(year, soldProducts);

        return report with {Month = month };
    }

    /// <summary>
    /// Rows for the Scope 3.11 tab in the Atmoz collection file, for one whole calendar year.
    /// Built from the same report as the 3.11 page, so the numbers always match.
    /// </summary>
    [HasPermission(Permission.ReadSoldProductUsage)]
    [HttpGet("atmoz-export/products")]
    public async Task<AtmozScope311ExportResponse> GetAtmozExport(
        [FromQuery, BindRequired, Range(2000, 2100, ErrorMessage = "Ange ett år mellan 2000 och 2100.")] int year)
    {
        var report = await GetEnergyConsumption(year);

        // Activity is quantity × kWh × lifetime, so a row is only measured if the quantities are measured too.
        var yearStart = new DateOnly(year, 1, 1);
        var productsWithEstimatedQuantity = await dbContext.MobigoMaterialLines
            .Where(line => line.Date >= yearStart && line.Date < yearStart.AddYears(1)
                && line.Quantity > 0 && line.MeasurementQuality != "measured")
            .Select(line => line.ProductId)
            .Distinct()
            .ToListAsync();
        var products = report.Products
            .Select(product => productsWithEstimatedQuantity.Contains(product.ProductId)
                ? product with { MeasurementQuality = "estimated" }
                : product)
            .ToList();

        return new AtmozScope311ExportResponse(
            year,
            EnergyConsumptionCalculator.BuildAtmozRows(products),
            // Unsold products and products with no energy use never give a row, so they need no warning.
            report.Products
                .Where(product => product.Missing.Count > 0 && product.Quantity > 0 && product.KwhPerYear != 0)
                .ToList());
    }
}
