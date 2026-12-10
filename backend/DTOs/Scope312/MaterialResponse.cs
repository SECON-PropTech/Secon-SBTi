namespace SeconSbtiBackend.DTOs.Scope312;

public sealed record MaterialResponse(
    Guid Id,
    string Name,
    Guid TreatmentId,
    string TreatmentName
);