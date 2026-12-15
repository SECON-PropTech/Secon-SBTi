namespace SeconSbtiBackend.Importing.VismaGoods;

public enum VismaGoodsImportStatus
{
    Ok,
    Blocked,
    InvalidFile,
    InvalidUser
}

public sealed record VismaGoodsImportResult(
    VismaGoodsImportStatus Status,
    VismaGoodsImportResponse? Response = null,
    string? Message = null);

public interface IVismaGoodsImportService
{
    Task<VismaGoodsImportResult> PreviewAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken);

    Task<VismaGoodsImportResult> ImportAsync(
        Stream content,
        string fileName,
        Guid importedBy,
        CancellationToken cancellationToken);
}
