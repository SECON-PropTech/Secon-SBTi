using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Controllers;

[ApiController]
[Authorize]
[Route("api/supplier-category-allocations")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class SupplierCategoryAllocationsController(
    ISupplierCategoryAllocationService service) : ControllerBase
{
    [HasPermission(Permission.ReadPurchasedGoodsAndServices)]
    [HttpGet("suppliers")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<SupplierResponse>>> GetSuppliers(
        [FromQuery] Guid? purchaseCategoryId,
        CancellationToken cancellationToken)
    {
        if (purchaseCategoryId == Guid.Empty)
        {
            return this.FieldValidationProblem(
                "purchaseCategoryId",
                "Välj en giltig kategori.");
        }

        return Ok(await service.GetSuppliersAsync(
            purchaseCategoryId, cancellationToken));
    }

    [HasPermission(Permission.ReadPurchasedGoodsAndServices)]
    [HttpGet("categories")]
    public async Task<ActionResult<List<PurchaseCategoryResponse>>> GetCategories(
        CancellationToken cancellationToken) =>
        Ok(await service.GetCategoriesAsync(cancellationToken));

    [HasPermission(Permission.ReadPurchasedGoodsAndServices)]
    [HttpGet("{supplierId:guid}")]
    [ProducesResponseType(
        typeof(List<SupplierCategoryAllocationResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<SupplierCategoryAllocationResponse>>>
        GetAllocations(
            Guid supplierId,
            CancellationToken cancellationToken) =>
        ToActionResult(await service.GetAsync(
            supplierId, cancellationToken));

    [HasPermission(Permission.WritePurchasedGoodsAndServices)]
    [HttpPut("{supplierId:guid}")]
    [ProducesResponseType(
        typeof(List<SupplierCategoryAllocationResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<SupplierCategoryAllocationResponse>>>
        UpdateAllocations(
            Guid supplierId,
            [FromBody] UpdateSupplierCategoryAllocationsRequest request,
            CancellationToken cancellationToken) =>
        ToActionResult(await service.UpdateAsync(
            supplierId, request, cancellationToken));

    private ActionResult<List<SupplierCategoryAllocationResponse>> ToActionResult(
        SupplierCategoryAllocationResult result) => result.Status switch
        {
            SupplierCategoryAllocationStatus.Success =>
                Ok(result.Value),

            SupplierCategoryAllocationStatus.ValidationError =>
                ValidationProblem(new ValidationProblemDetails(result.Errors!)
                {
                    Title = "En eller flera uppgifter behöver rättas.",
                    Status = StatusCodes.Status400BadRequest
                }),

            SupplierCategoryAllocationStatus.NotFound =>
                NotFound(new { message = result.Message }),

            _ => throw new InvalidOperationException(
                "Unknown supplier allocation result.")
        };
}
