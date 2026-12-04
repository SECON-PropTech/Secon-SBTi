using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Controllers;

/// <summary>
/// Replaces energy values, measurement quality and comment.
/// Changes or clears the group only when UpdateGroup is true.
/// 204 when saved, 404 if the product does not exist, 400 if the requested group does not exist.
/// </summary>
[ApiController]
[Route("api/products")]
public class ProductsController(ApplicationDbContext dbContext) : ControllerBase
{
    /// <summary>
    /// All sold products with their standard values, sorted by name (FK-AB.3).
    /// Should be used by the frontend to pick a product when registering a manual line.
    /// </summary>
    [HttpGet]
    public async Task<IReadOnlyList<SoldProductResponse>> GetAll()
    {
        return await dbContext.SoldProducts
            .OrderBy(product => product.Name)
            .Select(product => new SoldProductResponse(
                product.Id,
                product.ArticleNo,
                product.Name,
                product.GroupId,
                product.Group == null ? null : product.Group.Name, // "?." is not allowed in EF queries, so the null check is written out.
                product.KwhPerYear,
                product.LifetimeYears,
                product.MeasurementQuality,
                product.Comment))
            .ToListAsync();
    }

    public async Task<IActionResult> Update(
    Guid id,
    UpdateSoldProductRequest request)
{
    var product = await dbContext.SoldProducts.FindAsync(id);

    if (product is null)
    {
        return NotFound();
    }

    if (request.UpdateGroup &&
        request.groupId is not null &&
        !await dbContext.ProductGroups.AnyAsync(
            group => group.Id == request.groupId))
    {
        ModelState.AddModelError(
            nameof(request.groupId),
            $"Product group {request.groupId} does not exist.");

        return ValidationProblem();
    }

    if (request.UpdateGroup)
    {
        product.GroupId = request.groupId;
    }

    product.KwhPerYear = request.KwhPerYear;
    product.LifetimeYears = request.LifetimeYears;
    product.MeasurementQuality = request.MeasurementQuality;
    product.Comment = request.Comment;

    await dbContext.SaveChangesAsync();

    return NoContent();
}



    /// <summary>
    /// Updates the product's group. Shared by scopes 3.11 and 3.12.
    /// </summary>
    [HttpPut("{id:guid}/group")]
    public async Task<IActionResult> UpdateGroup(
        Guid id,
        UpdateProductGroupRequest request)
    {
        var product = await dbContext.SoldProducts.FindAsync(id);

        if (product is null)
        {
            return NotFound();
        }

        var groupExists = await dbContext.ProductGroups
            .AnyAsync(group => group.Id == request.GroupId);

        if (!groupExists)
        {
            return this.FieldValidationProblem(
                "groupId",
                "Produktgruppen finns inte.");
        }

        product.GroupId = request.GroupId!.Value;
        await dbContext.SaveChangesAsync();

        return NoContent();
    }
}