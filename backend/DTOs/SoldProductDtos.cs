using System.ComponentModel.DataAnnotations;

namespace SeconSbtiBackend.DTOs;

/// <summary>
/// Request body for PUT /api/products/{id}: manual input of a sold product's data (FK-DI.02, FK-AB.3).
/// Null means "not set" and is not the same as 0 (IF-SG.03).
/// </summary>
public record UpdateSoldProductRequest
{
    /// <summary>
    /// Product group the product is reported in. Null = no group yet.
    /// </summary>
    public Guid? groupId { get; init; }


    /// <summary>
    /// True only when the user intentionally changes or clears the product group.
    /// </summary>
    public bool UpdateGroup { get; init; }

    /// <summary>
    /// Energy use per year in kWh. 0 is allowed (product uses no electricity).
    /// </summary>
    [Range(0d, 1_000_000_000d, ErrorMessage = "Ange kWh per år mellan 0 och 1 000 000 000.")]
    public decimal? KwhPerYear { get; init; }

    /// <summary>
    /// Lifetime in years. Must be above 0, same rule as the database.
    /// </summary>
    [Range(0d, 1_000d, MinimumIsExclusive = true, ErrorMessage = "Ange en livslängd över 0 och högst 1 000 år.")]
    public decimal? LifetimeYears { get; init; }

    /// <summary>
    /// "measured" or "estimated" (FK-DI.08).
    /// </summary>
    [Required(ErrorMessage = "Ange om värdet är uppmätt eller uppskattat.")]
    [AllowedValues("measured", "estimated", ErrorMessage = "Välj uppmätt eller uppskattat.")]
    public string? MeasurementQuality { get; init; }

    /// <summary>
    /// Free text, e.g. where an estimate comes from (FK-DI.08).
    /// </summary>
    public string? Comment { get; init; }
}

/// <summary>
/// Request body for POST /api/products: a new sold product added from Scope 3.11 or Scope 3.12.
/// Fields the user leaves empty stay null and are filled in later from the other scope.
/// </summary>
public record CreateSoldProductRequest
{
    [Required(ErrorMessage = "Ange ett namn på produkten.")]
    public string? Name { get; init; }

    /// <summary>
    /// Optional. The Mobigo import finds products by article number, so it should be set when known.
    /// </summary>
    public string? ArticleNo { get; init; }

    public Guid? GroupId { get; init; }

    /// <summary>
    /// Scope 3.11 only. Same rule as UpdateSoldProductRequest.
    /// </summary>
    [Range(0d, 1_000_000_000d, ErrorMessage = "Ange kWh per år mellan 0 och 1 000 000 000.")]
    public decimal? KwhPerYear { get; init; }

    /// <summary>
    /// Scope 3.11 only. Same rule as UpdateSoldProductRequest.
    /// </summary>
    [Range(0d, 1_000d, MinimumIsExclusive = true, ErrorMessage = "Ange en livslängd över 0 och högst 1 000 år.")]
    public decimal? LifetimeYears { get; init; }
}

/// <summary>
/// One sold product with its standard values, for GET /api/products (FK-AB.3).
/// Should be used by the frontend to pick a product when registering a manual line.
/// Null means "not set" and is not the same as 0 (IF-SG.03).
/// </summary>
public record SoldProductResponse(
    Guid Id,
    string? ArticleNo,
    string Name,
    Guid? GroupId,
    string? GroupName,
    decimal? KwhPerYear,
    decimal? LifetimeYears,
    string MeasurementQuality,
    string? Comment);
