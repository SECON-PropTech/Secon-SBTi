using System.ComponentModel.DataAnnotations;

namespace SeconSbtiBackend.DTOs.Scope312;

public sealed class CreateWasteTreatmentRequest
{
    [Required(ErrorMessage = "Ange slutbehandlingens namn.")]
    [StringLength(100, ErrorMessage = "Namnet får vara högst 100 tecken.")]
    public string? Name { get; init; }
}