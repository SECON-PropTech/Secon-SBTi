using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs.Scope312;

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
    [HasPermission(Permission.ReadSoldProductEndOfLife)]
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
}