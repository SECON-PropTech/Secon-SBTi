using Microsoft.AspNetCore.Mvc;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Controllers;

/// <summary>
/// Which Visma accounts count as purchased services (scope 3.1), and the service category each is reported in.
/// </summary>
[ApiController]
[Route("api/service-account-mappings")]
public class ServiceAccountMappingsController(IServiceAccountMappingService mappingService) : ControllerBase
{
    /// <summary>
    /// All mapped accounts, sorted by account number.
    /// </summary>
    [HttpGet]
    [HasAnyPermission(Permission.ReadPurchasedGoodsAndServices, Permission.ManageServiceAccounts)]
    public async Task<List<ServiceAccountMappingResponse>> GetAll(CancellationToken cancellationToken)
    {
        return await mappingService.GetAllAsync(cancellationToken);
    }

    /// <summary>
    /// Maps an account to a service category.
    /// 201 when saved, 400 if the request is invalid, the account is already mapped or the category does not exist.
    /// </summary>
    [HttpPost]
    [HasPermission(Permission.ManageServiceAccounts)]
    [ProducesResponseType(typeof(ServiceAccountMappingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ServiceAccountMappingResponse>> Create(
        CreateServiceAccountMappingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mappingService.CreateAsync(request, cancellationToken);

        return ToActionResult(result, () => StatusCode(StatusCodes.Status201Created, result.Value));
    }

    /// <summary>
    /// Changes the category and label of a mapped account. The account number can't be changed.
    /// 204 when saved, 404 if the account is not mapped, 400 if the request is invalid or the category does not exist.
    /// </summary>
    [HttpPut("{accountNo}")]
    [HasPermission(Permission.ManageServiceAccounts)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        string accountNo,
        UpdateServiceAccountMappingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mappingService.UpdateAsync(accountNo, request, cancellationToken);

        return ToActionResult(result, NoContent);
    }

    /// <summary>
    /// Removes the mapping of an account.
    /// 204 when deleted, 404 if the account is not mapped, 409 if purchased services are registered on the account.
    /// </summary>
    [HttpDelete("{accountNo}")]
    [HasPermission(Permission.ManageServiceAccounts)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(string accountNo, CancellationToken cancellationToken)
    {
        var result = await mappingService.DeleteAsync(accountNo, cancellationToken);

        return ToActionResult(result, NoContent);
    }

    /// <summary>
    /// Adds the standard list (the 26 service categories and Secon's accounts from 2025) where it is missing.
    /// Existing categories and mappings are left as they are.
    /// </summary>
    [HttpPost("defaults")]
    [HasPermission(Permission.ManageServiceAccounts)]
    public async Task<ServiceAccountDefaultsResponse> AddDefaults(CancellationToken cancellationToken)
    {
        return await mappingService.AddDefaultsAsync(cancellationToken);
    }

    private ActionResult ToActionResult(ServiceAccountMappingResult result, Func<ActionResult> onSuccess)
    {
        return result.Status switch
        {
            ServiceAccountMappingStatus.Success => onSuccess(),
            ServiceAccountMappingStatus.ValidationError => this.FieldValidationProblem(result.Field!, result.Message!),
            ServiceAccountMappingStatus.NotFound => NotFound(new { message = result.Message }),
            ServiceAccountMappingStatus.Conflict => Conflict(new { message = result.Message }),
            _ => throw new InvalidOperationException("Okänt resultat för tjänstekonton.")
        };
    }
}
