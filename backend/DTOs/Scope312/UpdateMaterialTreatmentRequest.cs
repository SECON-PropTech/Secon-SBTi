using System.ComponentModel.DataAnnotations;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.DTOs.Scope312;

public sealed class UpdateMaterialTreatmentRequest
{
    [Required(ErrorMessage = "Välj en slutbehandling.")]
    [NotEmptyGuid(ErrorMessage = "Välj en giltig slutbehandling.")]
    public Guid? TreatmentId { get; init; }
}