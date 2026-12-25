using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Models;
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
    [HasPermission(Permission.ReadSoldProductUsage, Permission.ReadSoldProductEndOfLife)]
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
    /// Adds a sold product from Scope 3.11 or Scope 3.12. Only the fields the user fills in are set,
    /// the rest stay null until they are filled in from the other scope, like products from the Mobigo import.
    /// 201 with the new id, 400 if the group does not exist, the article number is already used,
    /// or a product without an article number already has the same name.
    /// </summary>
    [HasPermission(Permission.WriteSoldProductUsage, Permission.WriteSoldProductEndOfLife)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateSoldProductRequest request)
    {
        var articleNo = string.IsNullOrWhiteSpace(request.ArticleNo) ? null : request.ArticleNo.Trim();

        if (request.GroupId is not null &&
            !await dbContext.ProductGroups.AnyAsync(group => group.Id == request.GroupId))
        {
            return this.FieldValidationProblem("groupId", "Produktgruppen finns inte.");
        }

        var product = new SoldProduct
        {
            Id = Guid.NewGuid(),
            Name = request.Name!.Trim(),
            ArticleNo = articleNo,
            GroupId = request.GroupId,
            KwhPerYear = request.KwhPerYear,
            LifetimeYears = request.LifetimeYears,
            MeasurementQuality = "estimated"
        };

        dbContext.SoldProducts.Add(product);

        // The database decides what a duplicate is: article_no is unique, and so is the name
        // (ignoring case and extra spaces) for products without an article number.
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } duplicate)
        {
            return duplicate.ConstraintName == "sold_product_name_key_uq"
                ? this.FieldValidationProblem("name", "Det finns redan en produkt utan artikelnummer med det namnet.")
                : this.FieldValidationProblem("articleNo", "Artikelnumret används redan av en annan produkt.");
        }

        return StatusCode(StatusCodes.Status201Created, new { product.Id });
    }

    /// <summary>
    /// Replaces energy values, measurement quality and comment.
    /// Changes or clears the group only when UpdateGroup is true.
    /// </summary>
    [HasPermission(Permission.WriteSoldProductUsage)]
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
            return this.FieldValidationProblem("groupId", "Produktgruppen finns inte.");
        }

        if (request.UpdateGroup)
        {
            product.GroupId = request.groupId;
        }

        product.KwhPerYear = request.KwhPerYear;
        product.LifetimeYears = request.LifetimeYears;
        product.MeasurementQuality = request.MeasurementQuality!;
        product.Comment = request.Comment;

        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Updates the product's group independently of its energy values.
    /// Shared by Scope 3.11 and Scope 3.12.
    /// </summary>
    [HasPermission(Permission.WriteSoldProductUsage, Permission.WriteSoldProductEndOfLife)]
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