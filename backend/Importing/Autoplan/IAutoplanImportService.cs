namespace SeconSbtiBackend.Importing.Autoplan;

public enum AutoplanImportStatus
{
    Ok,
    InvalidFile
}

public sealed record AutoplanImportResult(
    AutoplanImportStatus Status,
    AutoplanImportResponse? Response = null,
    string? Message = null);

public interface IAutoplanImportService
{
    Task<AutoplanImportResult> PreviewAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken);
}