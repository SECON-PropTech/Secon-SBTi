namespace SeconSbtiBackend.Importing.Autoplan;

/// <summary>
/// Reads an uploaded Autoplan PDF and prepares a preview.
/// </summary>
public sealed class AutoplanImportService : IAutoplanImportService
{
    public const long MaxFileSize = 10 * 1024 * 1024;

    public async Task<AutoplanImportResult> PreviewAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken)
    {
        try
        {
            var (name, bytes) = await ReadFileAsync(
                content,
                fileName,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            var statements = AutoplanStatementParser.Parse(bytes);

            cancellationToken.ThrowIfCancellationRequested();

            var fuelings = statements
                .SelectMany(statement => statement.Fuelings)
                .ToList();

            var issues = statements
                .Where(statement => !statement.IsReconciled)
                .Select(statement => new AutoplanPreviewIssue(
                    PageNumber: statement.PageNumber,
                    Code: AutoplanPreviewIssueCodes.TotalMismatch,
                    Message:
                        "Tankningsradernas litersumma stämmer inte " +
                        "med summeringsraden i underlaget."))
                .ToList();

            var response = new AutoplanImportResponse(
                FileName: name,
                PeriodFrom: statements.Min(
                    statement => statement.PeriodFrom),
                PeriodTo: statements.Max(
                    statement => statement.PeriodTo),
                FuelingDateFrom: fuelings.Count == 0
                    ? null
                    : fuelings.Min(fueling => fueling.Date),
                FuelingDateTo: fuelings.Count == 0
                    ? null
                    : fuelings.Max(fueling => fueling.Date),
                Statements: statements,
                Issues: issues);

            return new AutoplanImportResult(
                AutoplanImportStatus.Ok,
                response);
        }
        catch (AutoplanFileFormatException exception)
        {
            return InvalidFile(exception.Message);
        }
        catch (OverflowException)
        {
            return InvalidFile(
                "Den sammanlagda mängden i underlaget är för stor.");
        }
    }

    private static async Task<(string Name, byte[] Content)> ReadFileAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new AutoplanFileFormatException(
                "Filen saknar filnamn.");
        }

        // Handle file names from both Windows and Unix clients.
        var name = Path.GetFileName(
            fileName.Replace('\\', '/'));

        if (!string.Equals(
                Path.GetExtension(name),
                ".pdf",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new AutoplanFileFormatException(
                "Endast PDF-filer stöds.");
        }

        using var buffer = new MemoryStream();

        await content.CopyToAsync(
            buffer,
            cancellationToken);

        if (buffer.Length == 0)
        {
            throw new AutoplanFileFormatException(
                "Filen är tom.");
        }

        if (buffer.Length > MaxFileSize)
        {
            throw new AutoplanFileFormatException(
                "Filen är större än 10 MB.");
        }

        return (name, buffer.ToArray());
    }

    private static AutoplanImportResult InvalidFile(string message)
    {
        return new AutoplanImportResult(
            AutoplanImportStatus.InvalidFile,
            Message: message);
    }
}