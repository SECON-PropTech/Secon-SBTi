using ClosedXML.Excel;

namespace tests.ImportingTests.Mobigo;

/// <summary>
/// Test helper: builds a Mobigo "uppdragsrader" Excel file in memory.
/// </summary>
internal sealed class MobigoFileBuilder
{
    public const int HeaderRow = 1;
    public const int FirstLineRow = 2;

    private static readonly string[] DefaultHeaders =
    [
        "Uppdrag",
        "Task",
        "Kund",
        "Nr",
        "Namn",
        "Leveransdatum",
        "Antal",
        "Enhet",
        "Fakturerad",
        "Á-pris",
        "",
        "Summa"
    ];

    private string[] _headers = DefaultHeaders;
    private readonly List<object?[]> _rows = [];

    public static MobigoFileBuilder Standard() =>
        new MobigoFileBuilder()
            .Line(
                "10001", "Avslutad", "Kund AB",
                "700002115", "Material",
                new DateTime(2026, 1, 10),
                2m, "st", "Nej",
                100m, 0m, 200m)
            .Line(
                "10002", "Pågående", "Acme AB",
                "SAS61.03", "Arbete",
                new DateTime(2026, 2, 3),
                3m, "tim", "Ja",
                200m, 0m, 600m)
            .Total(800m);

    public MobigoFileBuilder WithHeaders(params string[] headers)
    {
        _headers = headers;
        return this;
    }

    /// <summary>
    /// Adds a complete data row.
    /// </summary>
    public MobigoFileBuilder Line(
        string workOrder,
        string? status = "Avslutad",
        string? customer = "Kund AB",
        object? articleNumber = null,
        string? name = "Material",
        DateTime? deliveryDate = null,
        decimal? quantity = 1m,
        string? unit = "st",
        string? invoiced = "Nej",
        decimal? unitPrice = 100m,
        decimal? discount = 0m,
        decimal? amount = 100m)
    {
        _rows.Add(
            [
                workOrder,
                status,
                customer,
                articleNumber,
                name,
                deliveryDate,
                quantity,
                unit,
                invoiced,
                unitPrice,
                discount.HasValue ? (double)discount.Value : null,
                amount
            ]
        );

        return this;
    }

    public MobigoFileBuilder BlankRow()
    {
        _rows.Add(new object?[DefaultHeaders.Length]);
        return this;
    }

    public MobigoFileBuilder Total(decimal? total)
    {
        _rows.Add(["SUMMA:", total]);
        return this;
    }

    public MobigoFileBuilder RawRow(params object?[] cells)
    {
        _rows.Add(cells);
        return this;
    }

    public byte[] ToBytes()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Uppdragsrader");

        for (var column = 0; column < _headers.Length; column++)
        {
            Write(sheet.Cell(1, column + 1), _headers[column]);
        }

        var rowNumber = 2;

        foreach (var row in _rows)
        {
            for (var column = 0; column < row.Length; column++)
            {
                Write(sheet.Cell(rowNumber, column + 1), row[column]);
            }

            rowNumber++;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }

    public MemoryStream ToStream() => new(ToBytes());

    private static void Write(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null:
                break;
            case string text:
                cell.Value = text;
                break;
            case DateTime date:
                cell.Value = date;
                cell.Style.DateFormat.Format = "yyyy-mm-dd";
                break;
            case decimal number:
                cell.Value = number;
                break;
            case double number:
                cell.Value = number;
                break;
            case int number:
                cell.Value = number;
                break;
            default:
                throw new ArgumentException(
                    $"Unsupported cell type {value.GetType().Name}.");
        }
    }
}
