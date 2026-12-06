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
    [Range(0d, 1_000_000_000d)]
    public decimal? KwhPerYear { get; init; }

    /// <summary>
    /// Lifetime in years. Must be above 0, same rule as the database.
    /// </summary>
    [Range(0d, 1_000d, MinimumIsExclusive = true)]
    public decimal? LifetimeYears { get; init; }

    /// <summary>
    /// "measured" or "estimated" (FK-DI.08).
    /// </summary>
    [AllowedValues("measured", "estimated")]
    public required string MeasurementQuality { get; init; }

    /// <summary>
    /// Free text, e.g. where an estimate comes from (FK-DI.08).
    /// </summary>
    public string? Comment { get; init; }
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
