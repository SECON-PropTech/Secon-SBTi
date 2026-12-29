using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs.Scope312;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Controllers;

[ApiController]
[Route("api/materials")]
public sealed class MaterialsController(
    ApplicationDbContext dbContext) : ControllerBase
{
    /// <summary>
    /// Returns all registered materials and their end-of-life treatment.
    /// Includes materials that are not yet linked to any product.
    /// </summary>
    [HasPermission(
        Permission.ReadSoldProductEndOfLife,
        Permission.ManageMaterials)]
    [HttpGet]
    public async Task<IReadOnlyList<MaterialResponse>> GetAll(
        CancellationToken cancellationToken)
    {
        return await dbContext.Materials
            .OrderBy(material => material.Name)
            .ThenBy(material => material.Id)
            .Select(material => new MaterialResponse(
                material.Id,
                material.Name,
                material.EolTreatmentId,
                material.EolTreatment.Name))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Creates a material in the shared catalogue.
    /// Requires a name and an existing end-of-life treatment.
    /// Returns 201 when created and 400 for invalid input or a duplicate name.
    /// </summary>
    [HasPermission(Permission.ManageMaterials)]
    [HttpPost]
    [ProducesResponseType(typeof(MaterialResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        CreateMaterialRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name!.Trim();

        var treatment = await dbContext.WasteTreatments
            .SingleOrDefaultAsync(
                row => row.Id == request.TreatmentId!.Value,
                cancellationToken);

        if (treatment is null)
        {
            return this.FieldValidationProblem(
                "treatmentId",
                "Slutbehandlingen finns inte.");
        }

        if (await dbContext.Materials.AnyAsync(
                material => material.Name == name,
                cancellationToken))
        {
            return this.FieldValidationProblem(
                "name",
                "Det finns redan ett material med det namnet.");
        }

        var material = new Material
        {
            Id = Guid.NewGuid(),
            Name = name,
            EolTreatmentId = treatment.Id
        };

        dbContext.Materials.Add(material);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "material_name_key"
            })
        {
            // The database also protects against concurrent duplicate requests.
            return this.FieldValidationProblem(
                "name",
                "Det finns redan ett material med det namnet.");
        }

        return StatusCode(
            StatusCodes.Status201Created,
            new MaterialResponse(
                material.Id,
                material.Name,
                treatment.Id,
                treatment.Name));
    }

    /// <summary>
    /// Changes the end-of-life treatment of an existing material.
    /// The change applies to every product that uses the material.
    /// Returns 204 when saved, 404 if the material does not exist,
    /// or 400 if the request or treatment is invalid.
    /// </summary>
    [HasPermission(Permission.ManageMaterials)]
    [HttpPut("{materialId:guid}/treatment")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTreatment(
        Guid materialId,
        UpdateMaterialTreatmentRequest request,
        CancellationToken cancellationToken)
    {
        var material = await dbContext.Materials
            .SingleOrDefaultAsync(
                row => row.Id == materialId,
                cancellationToken);

        if (material is null)
        {
            return NotFound();
        }

        var treatmentId = request.TreatmentId!.Value;

        var treatmentExists = await dbContext.WasteTreatments
            .AnyAsync(
                treatment => treatment.Id == treatmentId,
                cancellationToken);

        if (!treatmentExists)
        {
            return this.FieldValidationProblem(
                "treatmentId",
                "Slutbehandlingen finns inte.");
        }

        material.EolTreatmentId = treatmentId;

        await dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}