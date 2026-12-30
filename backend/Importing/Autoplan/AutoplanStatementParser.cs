using System.Globalization;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;

namespace SeconSbtiBackend.Importing.Autoplan;

/// <summary>
/// Reads text-based Autoplan driver statements.
/// The supported layout has one statement per vehicle and page.
/// </summary>
public static class AutoplanStatementParser
{
    // Autoplan is part of Swedbank. This VAT number appears on the statement.
    private const string AutoplanVatNumber = "SE663000013801";
    private const string TotalLabel = "Driftskostnader";
    private const string DatePattern = @"\d{2}-\d{2}-\d{2}";

    // PDF coordinates are measured in points.
    private const double RowTolerance = 2;
    private const double ColumnTolerance = 2;

    // Keep the full cost code. Mapping to the application's fuel types
    // belongs in the import validation step.
    private static readonly string[] FuelPrefixes =
    [
        "DIESEL",
        "BIODIESEL",
        "BENSIN"
    ];

    // Supports both "1.484,41" and "1484,41", with an optional trailing minus.
    private static readonly Regex AmountPattern = new(
        @"^(?:\d{1,3}(?:\.\d{3})+|\d+),\d{2}-?$");

    private static readonly Regex LineDatePattern = new(
        @"^\d{6}$");

    private static readonly Regex InvoiceNumberPattern = new(
        @"Fakturanummer\s*:\s*(?<value>\d+)");

    private static readonly Regex PeriodPattern = new(
        $@"För period\s*:\s*(?<from>{DatePattern})\s*-\s*(?<to>{DatePattern})");

    private static readonly Regex VehiclePattern = new(
        @"Objektid\s*:\s*(?<value>\S+)");

    private static readonly Regex ModelPattern = new(
        @"Fabrikat\s*:\s*(?<value>.+?)\s+Årsmodell");

    public static IReadOnlyList<ParsedAutoplanStatement> Parse(byte[] pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);

        if (pdf.Length == 0)
        {
            throw new AutoplanFileFormatException("Filen är tom.");
        }

        try
        {
            using var document = PdfDocument.Open(pdf);
            var pages = document.GetPages().ToList();

            if (pages.Count == 0)
            {
                throw new AutoplanFileFormatException(
                    "PDF-filen innehåller inga sidor.");
            }

            if (pages.All(page => page.Letters.Count == 0))
            {
                throw new AutoplanScannedPdfException(
                    "PDF-filen saknar läsbar text. Använd en textbaserad PDF från Autoplan.");
            }

            var pageRows = pages.Select(ReadRows).ToList();

            var containsAutoplanIdentifier = pageRows
                .SelectMany(rows => rows)
                .Any(row => Text(row).Contains(
                    AutoplanVatNumber,
                    StringComparison.Ordinal));

            if (!containsAutoplanIdentifier)
            {
                throw new AutoplanFileFormatException(
                    "Filen känns inte igen som en förarredovisning från Autoplan.");
            }

            var statements = new List<ParsedAutoplanStatement>();

            for (var index = 0; index < pageRows.Count; index++)
            {
                try
                {
                    statements.Add(ParsePage(
                        pageRows[index],
                        index + 1));
                }
                catch (AutoplanFileFormatException exception)
                {
                    throw new AutoplanFileFormatException(
                        $"Sida {index + 1}: {exception.Message}");
                }
            }

            return statements;
        }
        catch (PdfDocumentFormatException)
        {
            throw new AutoplanFileFormatException(
                "Filen kunde inte läsas som en PDF.");
        }
        catch (FormatException)
        {
            throw new AutoplanFileFormatException(
                "Ett datum eller belopp i Autoplan-underlaget kunde inte läsas.");
        }
        catch (OverflowException)
        {
            throw new AutoplanFileFormatException(
                "Ett belopp i Autoplan-underlaget är för stort.");
        }
    }

    private static ParsedAutoplanStatement ParsePage(
        List<List<Word>> rows,
        int pageNumber)
    {
        var texts = rows.Select(Text).ToList();

        var headerIndex = rows.FindIndex(
            row => row.Any(word => word.Text == "Kostnadskod"));

        if (headerIndex < 0)
        {
            throw new AutoplanFileFormatException(
                "Kolumnrubriken 'Kostnadskod' saknas.");
        }

        var totalIndex = rows.FindIndex(
            headerIndex,
            row => row[0].Text == TotalLabel);

        if (totalIndex < 0)
        {
            throw new AutoplanFileFormatException(
                $"Summeringsraden '{TotalLabel}' saknas.");
        }

        var supplierLeft = ColumnLeft(
            rows[headerIndex],
            "Leverantör");

        var costCodeLeft = ColumnLeft(
            rows[headerIndex],
            "Kostnadskod");

        var registrationNumber = FindMatch(
                texts,
                VehiclePattern,
                "Objektid")
            .Groups["value"].Value;

        var period = FindMatch(
            texts,
            PeriodPattern,
            "För period");

        var periodFrom = ParseDate(
            period.Groups["from"].Value,
            "yy-MM-dd");

        var periodTo = ParseDate(
            period.Groups["to"].Value,
            "yy-MM-dd");

        if (periodTo < periodFrom)
        {
            throw new AutoplanFileFormatException(
                "Periodens slutdatum ligger före startdatumet.");
        }

        var fuelings = new List<ParsedAutoplanFueling>();

        for (var index = headerIndex + 1; index < totalIndex; index++)
        {
            var row = rows[index];

            if (!LineDatePattern.IsMatch(row[0].Text))
            {
                continue;
            }

            var fueling = ParseFueling(
                row,
                index + 1,
                registrationNumber,
                supplierLeft,
                costCodeLeft);

            if (fueling is not null)
            {
                fuelings.Add(fueling);
            }
        }

        return new ParsedAutoplanStatement(
            PageNumber: pageNumber,
            InvoiceNumber: FindMatch(
                    texts,
                    InvoiceNumberPattern,
                    "Fakturanummer")
                .Groups["value"].Value,
            PeriodFrom: periodFrom,
            PeriodTo: periodTo,
            RegistrationNumber: registrationNumber,
            Model: FindMatch(
                    texts,
                    ModelPattern,
                    "Fabrikat och Årsmodell")
                .Groups["value"].Value,
            TotalLiters: TrailingAmounts(rows[totalIndex]).Quantity ?? 0m,
            Fuelings: fuelings);
    }

    private static ParsedAutoplanFueling? ParseFueling(
        List<Word> row,
        int rowNumber,
        string registrationNumber,
        double supplierLeft,
        double costCodeLeft)
    {
        var (liters, amountWordCount) = TrailingAmounts(row);
        var words = row[1..^amountWordCount];

        var costCode = Join(words.Where(
            word => word.BoundingBox.Left >=
                costCodeLeft - ColumnTolerance));

        // Leasing, insurance and corrections without a quantity
        // are not fueling registrations.
        if (costCode is null ||
            liters is null ||
            !FuelPrefixes.Any(prefix => costCode.StartsWith(
                prefix,
                StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        return new ParsedAutoplanFueling(
            RowNumber: rowNumber,
            Date: ParseDate(row[0].Text, "yyMMdd"),
            RegistrationNumber: registrationNumber,
            Station: Join(words.Where(word =>
                word.BoundingBox.Left >= supplierLeft - ColumnTolerance &&
                word.BoundingBox.Left < costCodeLeft - ColumnTolerance)),
            FuelCode: costCode,
            Liters: liters.Value);
    }

    // A row ends with quantity/litres, if present, followed by amount and VAT.
    private static (decimal? Quantity, int WordCount) TrailingAmounts(
        List<Word> row)
    {
        var amounts = Enumerable.Reverse(row)
            .TakeWhile(word => AmountPattern.IsMatch(word.Text))
            .Reverse()
            .ToList();

        if (amounts.Count is < 2 or > 3)
        {
            throw new AutoplanFileFormatException(
                $"Beloppen kunde inte läsas på raden '{Text(row)}'.");
        }

        return (
            amounts.Count == 3
                ? ParseAmount(amounts[0].Text)
                : null,
            amounts.Count);
    }

    // Build rows from word coordinates rather than PDF content order.
    private static List<List<Word>> ReadRows(Page page)
    {
        var rows = new List<List<Word>>();

        foreach (var word in page.GetWords().OrderByDescending(Baseline))
        {
            if (rows.Count == 0 ||
                Baseline(rows[^1][0]) - Baseline(word) > RowTolerance)
            {
                rows.Add([]);
            }

            rows[^1].Add(word);
        }

        return rows
            .Select(row => row
                .OrderBy(word => word.BoundingBox.Left)
                .ToList())
            .ToList();
    }

    private static double Baseline(Word word)
    {
        return word.Letters[0].StartBaseLine.Y;
    }

    private static double ColumnLeft(
        List<Word> header,
        string heading)
    {
        var word = header.FirstOrDefault(
            candidate => candidate.Text == heading);

        return word?.BoundingBox.Left
            ?? throw new AutoplanFileFormatException(
                $"Kolumnen '{heading}' saknas.");
    }

    private static Match FindMatch(
        List<string> texts,
        Regex pattern,
        string fieldName)
    {
        return texts
            .Select(text => pattern.Match(text))
            .FirstOrDefault(match => match.Success)
            ?? throw new AutoplanFileFormatException(
                $"Fältet '{fieldName}' saknas i underlaget.");
    }

    private static string Text(List<Word> row)
    {
        return string.Join(" ", row.Select(word => word.Text));
    }

    private static string? Join(IEnumerable<Word> words)
    {
        var text = string.Join(" ", words.Select(word => word.Text));

        return text.Length == 0 ? null : text;
    }

    private static DateOnly ParseDate(
        string value,
        string format)
    {
        return DateOnly.ParseExact(
            value,
            format,
            CultureInfo.InvariantCulture);
    }

    // Autoplan uses Swedish amounts with a trailing minus for corrections.
    private static decimal ParseAmount(string value)
    {
        var amount = decimal.Parse(
            value.TrimEnd('-').Replace(".", "").Replace(',', '.'),
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture);

        return value.EndsWith('-') ? -amount : amount;
    }
}