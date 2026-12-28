namespace SeconSbtiBackend.Importing.VismaServices;

public enum VismaServicesImportStatus
{
    Ok,
    Blocked,
    InvalidFile,
    InvalidUser
}

public sealed record VismaServicesImportResult(
    VismaServicesImportStatus Status,
    VismaServicesImportResponse? Response = null,
    string? Message = null);

public interface IVismaServicesImportService
{
    Task<VismaServicesImportResult> PreviewAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken);

    Task<VismaServicesImportResult> ImportAsync(
        Stream content,
        string fileName,
        Guid importedBy,
        CancellationToken cancellationToken);
}
