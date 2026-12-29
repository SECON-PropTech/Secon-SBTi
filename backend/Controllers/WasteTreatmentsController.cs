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
[Route("api/waste-treatments")]
public sealed class WasteTreatmentsController(
    ApplicationDbContext dbContext) : ControllerBase
{
    /// <summary>
    /// Returns all end-of-life treatments, including unused treatments.
    /// Used when selecting a treatment for a material.
    /// </summary>
    [HasPermission(
        Permission.ReadSoldProductEndOfLife,
        Permission.ManageMaterials)]
    [HttpGet]
    public async Task<IReadOnlyList<WasteTreatmentResponse>> GetAll(
        CancellationToken cancellationToken)
    {
        return await dbContext.WasteTreatments
            .OrderBy(treatment => treatment.Name)
            .ThenBy(treatment => treatment.Id)
            .Select(treatment => new WasteTreatmentResponse(
                treatment.Id,
                treatment.Name))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Creates an end-of-life treatment in the shared catalogue.
    /// Returns 201 when created or 400 for invalid input or a duplicate name.
    /// </summary>
    [HasPermission(Permission.ManageMaterials)]
    [HttpPost]
    [ProducesResponseType(
        typeof(WasteTreatmentResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        CreateWasteTreatmentRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name!.Trim();

        var alreadyExists = await dbContext.WasteTreatments
            .AnyAsync(
                treatment => treatment.Name == name,
                cancellationToken);

        if (alreadyExists)
        {
            return this.FieldValidationProblem(
                "name",
                "Det finns redan en slutbehandling med det namnet.");
        }

        var treatment = new WasteTreatment
        {
            Id = Guid.NewGuid(),
            Name = name
        };

        dbContext.WasteTreatments.Add(treatment);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "waste_treatment_name_key"
            })
        {
            // Handles concurrent requests with the same treatment name.
            return this.FieldValidationProblem(
                "name",
                "Det finns redan en slutbehandling med det namnet.");
        }

        return StatusCode(
            StatusCodes.Status201Created,
            new WasteTreatmentResponse(
                treatment.Id,
                treatment.Name));
    }
}