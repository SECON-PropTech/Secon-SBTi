using Microsoft.AspNetCore.Mvc;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;

namespace SeconSbtiBackend.Controllers;

/// <summary>
/// The categories that purchased services are reported in. Read only: the 26 categories come from PropTech/Atmoz
/// and are added together with the standard list of service accounts.
/// </summary>
[ApiController]
[Route("api/service-categories")]
public class ServiceCategoriesController(IServiceAccountMappingService mappingService) : ControllerBase
{
    /// <summary>
    /// All service categories, sorted by name.
    /// </summary>
    [HttpGet]
    [HasAnyPermission(Permission.ReadPurchasedGoodsAndServices, Permission.ManageServiceAccounts)]
    public async Task<List<ServiceCategoryResponse>> GetAll(CancellationToken cancellationToken)
    {
        return await mappingService.GetCategoriesAsync(cancellationToken);
    }
}
