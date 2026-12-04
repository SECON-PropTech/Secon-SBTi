using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Controllers;

/// <summary>
/// Sold products shared by Scope 3.11 and Scope 3.12.
/// </summary>
[ApiController]
[Authorize]
[Route("api/products")]
public class ProductsController(ApplicationDbContext dbContext) : ControllerBase
{
    /// <summary>
    /// All sold products with their standard values, sorted by name.
    /// </summary>
    [HasPermission(Permission.ReadScope311, Permission.ReadScope312)]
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
                product.Group == null ? null : product.Group.Name,
                product.KwhPerYear,
                product.LifetimeYears,
                product.MeasurementQuality,
                product.Comment))
            .ToListAsync();
    }

    /// <summary>
    /// Replaces energy values, measurement quality and comment.
    /// Changes or clears the group only when UpdateGroup is true.
    /// </summary>
    [HasPermission(Permission.WriteScope311)]
    [HttpPut("{id:guid}")]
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
    /// Updates the product's group independently of its energy values.
    /// Shared by Scope 3.11 and Scope 3.12.
    /// </summary>
    [HasPermission(Permission.WriteScope311, Permission.WriteScope312)]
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