using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs.Scope312;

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
}