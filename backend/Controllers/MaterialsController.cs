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
}