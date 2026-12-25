namespace SeconSbtiBackend.DTOs;

public enum ServiceAccountMappingStatus
{
    Success,
    ValidationError,
    NotFound,
    Conflict
}

public sealed record ServiceAccountMappingResult(
    ServiceAccountMappingStatus Status,
    ServiceAccountMappingResponse? Value = null,
    string? Field = null,
    string? Message = null)
{
    public static ServiceAccountMappingResult Success(ServiceAccountMappingResponse? value = null) =>
        new(ServiceAccountMappingStatus.Success, Value: value);

    public static ServiceAccountMappingResult ValidationError(string field, string message) =>
        new(ServiceAccountMappingStatus.ValidationError, Field: field, Message: message);

    public static ServiceAccountMappingResult NotFound(string message) =>
        new(ServiceAccountMappingStatus.NotFound, Message: message);

    public static ServiceAccountMappingResult Conflict(string message) =>
        new(ServiceAccountMappingStatus.Conflict, Message: message);
}
