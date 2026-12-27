using System.ComponentModel.DataAnnotations;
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

/// <summary>
/// Delivered quantities of sold products for scopes 3.11 and 3.12.
/// Lines created here are manual, so they have no import batch.
/// </summary>
[ApiController]
[Authorize]
[Route("api/material-lines")]
public class MaterialLinesController(
    ApplicationDbContext dbContext) : ControllerBase
{
    /// <summary>
    /// Returns the lines of one product for a calendar year or month,
    /// sorted by date and ID.
    /// Missing product ID or invalid year/month gives 400.
    /// </summary>
    [HasPermission(
        Permission.ReadSoldProductUsage,
        Permission.ReadSoldProductEndOfLife)]
    [HttpGet]
    public async Task<IReadOnlyList<MaterialLineResponse>> GetByProductAndYear(
        [FromQuery, BindRequired] Guid productId,
        [FromQuery, BindRequired, Range(
            2000,
            2100,
            ErrorMessage = "Ange ett år mellan 2000 och 2100.")] int year,
        [FromQuery, Range(
            1,
            12,
            ErrorMessage = "Ange en månad mellan 1 och 12.")] int? month = null)
    {
        var periodStart = new DateOnly(year, month ?? 1, 1);

        var nextPeriodStart = month is null
            ? periodStart.AddYears(1)
            : periodStart.AddMonths(1);

        return await dbContext.MobigoMaterialLines
            .Where(line =>
                line.ProductId == productId &&
                line.Date >= periodStart &&
                line.Date < nextPeriodStart)
            .OrderBy(line => line.Date)
            .ThenBy(line => line.Id)
            .Select(line => new MaterialLineResponse(
                line.Id,
                line.ProductId,
                line.Quantity,
                line.Date,
                line.MeasurementQuality,
                line.Comment,
                line.ImportBatchId == null))
            .ToListAsync();
    }

    /// <summary>
    /// Registers a quantity of a product manually.
    /// Returns 201 with the new ID, or 400 for invalid input
    /// or an unknown product.
    /// </summary>
    [HasPermission(
        Permission.WriteSoldProductUsage,
        Permission.WriteSoldProductEndOfLife)]
    [HttpPost]
    public async Task<IActionResult> Create(MaterialLineRequest request)
    {
        if (!await dbContext.SoldProducts
                .AnyAsync(product => product.Id == request.ProductId))
        {
            return this.FieldValidationProblem(
                "productId",
                "Produkten finns inte.");
        }

        var materialLine = new MobigoMaterialLine
        {
            ImportBatchId = null,
            ProductId = request.ProductId!.Value,
            Quantity = request.Quantity!.Value,
            Date = request.Date!.Value,
            MeasurementQuality = request.MeasurementQuality!,
            Comment = request.Comment
        };

        dbContext.MobigoMaterialLines.Add(materialLine);
        await dbContext.SaveChangesAsync();

        return StatusCode(
            StatusCodes.Status201Created,
            new { materialLine.Id });
    }

    /// <summary>
    /// Replaces editable fields of a manual or imported line.
    /// Preserves the import connection.
    /// Returns 204 when saved, 404 for an unknown line,
    /// or 400 for invalid input or an unknown product.
    /// </summary>
    [HasPermission(
        Permission.WriteSoldProductUsage,
        Permission.WriteSoldProductEndOfLife)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        MaterialLineRequest request)
    {
        var materialLine = await dbContext.MobigoMaterialLines
            .FirstOrDefaultAsync(line => line.Id == id);

        if (materialLine is null)
        {
            return NotFound();
        }

        if (!await dbContext.SoldProducts
                .AnyAsync(product => product.Id == request.ProductId))
        {
            return this.FieldValidationProblem(
                "productId",
                "Produkten finns inte.");
        }

        materialLine.ProductId = request.ProductId!.Value;
        materialLine.Quantity = request.Quantity!.Value;
        materialLine.Date = request.Date!.Value;
        materialLine.MeasurementQuality = request.MeasurementQuality!;
        materialLine.Comment = request.Comment;

        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Deletes a manual or imported line.
    /// Returns 204 when deleted, or 404 when the line does not exist.
    /// </summary>
    [HasPermission(Permission.WriteSoldProductUsage)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deletedCount = await dbContext.MobigoMaterialLines
            .Where(line => line.Id == id)
            .ExecuteDeleteAsync();

        return deletedCount == 0
            ? NotFound()
            : NoContent();
    }
}