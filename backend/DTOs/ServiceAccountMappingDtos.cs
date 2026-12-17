using System.ComponentModel.DataAnnotations;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.DTOs;

/// <summary>
/// One of the 26 categories that purchased services are reported in, e.g. "IT- och datakonsulttjänster".
/// </summary>
public record ServiceCategoryResponse(Guid Id, string Name);

/// <summary>
/// A Visma account that counts as a purchased service, and the category it is reported in.
/// </summary>
public record ServiceAccountMappingResponse(
    string AccountNo,
    string? ServiceLabel,
    Guid ServiceCategoryId,
    string ServiceCategoryName);

/// <summary>
/// What can be changed on a mapping. The account number is not part of it, since it can't be changed.
/// </summary>
public class UpdateServiceAccountMappingRequest
{
    [Required(ErrorMessage = "Välj en tjänstekategori.")]
    [NotEmptyGuid(ErrorMessage = "Välj en giltig tjänstekategori.")]
    public Guid? ServiceCategoryId { get; init; }

    /// <summary>
    /// Optional, e.g. "Lokalhyra".
    /// </summary>
    [StringLength(100, ErrorMessage = "Benämningen får vara högst 100 tecken.")]
    public string? ServiceLabel { get; init; }
}

public sealed class CreateServiceAccountMappingRequest : UpdateServiceAccountMappingRequest
{
    [Required(ErrorMessage = "Ange ett kontonummer.")]
    [RegularExpression(@"^\d{4}$", ErrorMessage = "Kontonumret ska vara fyra siffror, t.ex. 6540.")]
    public string? AccountNo { get; init; }
}

/// <summary>
/// How much of the standard list was added. Zero for what already existed.
/// </summary>
public record ServiceAccountDefaultsResponse(int CategoriesAdded, int AccountsAdded);
