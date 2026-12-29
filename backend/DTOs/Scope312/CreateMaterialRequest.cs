using System.ComponentModel.DataAnnotations;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.DTOs.Scope312;

public sealed class CreateMaterialRequest
{
    [Required(ErrorMessage = "Ange materialets namn.")]
    [StringLength(100, ErrorMessage = "Namnet får vara högst 100 tecken.")]
    public string? Name { get; init; }

    [Required(ErrorMessage = "Välj en slutbehandling.")]
    [NotEmptyGuid(ErrorMessage = "Välj en giltig slutbehandling.")]
    public Guid? TreatmentId { get; init; }
}