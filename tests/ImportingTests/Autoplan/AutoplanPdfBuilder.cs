using System.Globalization;
using System.Text;

namespace tests.ImportingTests.Autoplan;

/// <summary>
/// Creates small PDF fixtures in memory.
/// Uses Helvetica with WinAnsi encoding for Swedish characters.
/// </summary>
internal sealed class AutoplanPdfBuilder
{
    public const int FirstFuelingRowNumber = 7;

    private static readonly Encoding PdfEncoding = Encoding.Latin1;

    private readonly List<List<PdfText>> pages = [];
    private int nextRowY;
    private bool reverseContentOrder;

    public static AutoplanPdfBuilder Standard()
    {
        return new AutoplanPdfBuilder()
            .Page()
            .Line()
            .Total("45,12");
    }

    public AutoplanPdfBuilder Page(
        string invoiceNumber = "900001",
        string registrationNumber = "ABC123",
        string model = "Volvo V60",
        string periodFrom = "26-01-01",
        string periodTo = "26-01-31")
    {
        pages.Add(
        [
            new(40, 800, "SE663000013801"),
            new(40, 780, $"Fakturanummer : {invoiceNumber}"),
            new(40, 760, $"För period : {periodFrom} - {periodTo}"),
            new(40, 740, $"Objektid : {registrationNumber}"),
            new(40, 720, $"Fabrikat : {model} Årsmodell : 2023"),
            new(40, 690, "Datum"),
            new(105, 690, "Leverantör"),
            new(270, 690, "Kostnadskod"),
            new(410, 690, "Antal/liter"),
            new(480, 690, "Kronor"),
            new(540, 690, "Moms")
        ]);

        nextRowY = 670;
        return this;
    }

    public AutoplanPdfBuilder EmptyPage()
    {
        pages.Add([]);
        nextRowY = 670;
        return this;
    }

    public AutoplanPdfBuilder Line(
        string date = "260110",
        string fuelCode = "DIESEL 7% RME",
        string? liters = "45,12",
        string? station = "PREEM STOCKHOLM")
    {
        var page = pages[^1];

        page.Add(new PdfText(40, nextRowY, date));

        if (station is not null)
        {
            page.Add(new PdfText(105, nextRowY, station));
        }

        page.Add(new PdfText(270, nextRowY, fuelCode));

        if (liters is not null)
        {
            page.Add(new PdfText(410, nextRowY, liters));
        }

        page.Add(new PdfText(480, nextRowY, "100,00"));
        page.Add(new PdfText(540, nextRowY, "25,00"));

        nextRowY -= 20;
        return this;
    }

    public AutoplanPdfBuilder Total(string liters)
    {
        var page = pages[^1];

        page.Add(new PdfText(40, nextRowY, "Driftskostnader"));
        page.Add(new PdfText(410, nextRowY, liters));
        page.Add(new PdfText(480, nextRowY, "100,00"));
        page.Add(new PdfText(540, nextRowY, "25,00"));

        nextRowY -= 20;
        return this;
    }

    public AutoplanPdfBuilder RemoveText(string text)
    {
        foreach (var page in pages)
        {
            page.RemoveAll(cell => cell.Text == text);
        }

        return this;
    }

    public AutoplanPdfBuilder ReplaceText(
        string original,
        string replacement)
    {
        foreach (var page in pages)
        {
            for (var index = 0; index < page.Count; index++)
            {
                if (page[index].Text == original)
                {
                    page[index] = page[index] with
                    {
                        Text = replacement
                    };
                }
            }
        }

        return this;
    }

    public AutoplanPdfBuilder ReverseContentOrder()
    {
        reverseContentOrder = true;
        return this;
    }

    public byte[] ToBytes()
    {
        if (pages.Count == 0)
        {
            throw new InvalidOperationException(
                "Add a page before building the PDF.");
        }

        var pageReferences = string.Join(
            " ",
            Enumerable.Range(0, pages.Count)
                .Select(index => $"{4 + index * 2} 0 R"));

        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            $"<< /Type /Pages /Kids [{pageReferences}] /Count {pages.Count} >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"
        };

        for (var index = 0; index < pages.Count; index++)
        {
            var contentObjectNumber = 5 + index * 2;

            objects.Add(
                "<< /Type /Page /Parent 2 0 R " +
                "/MediaBox [0 0 595 842] " +
                "/Resources << /Font << /F1 3 0 R >> >> " +
                $"/Contents {contentObjectNumber} 0 R >>");

            IEnumerable<PdfText> cells = pages[index];

            if (reverseContentOrder)
            {
                cells = cells.Reverse();
            }

            var content = string.Join(
                "\n",
                cells.Select(cell =>
                    $"BT /F1 10 Tf 1 0 0 1 {cell.X} {cell.Y} Tm " +
                    $"({Escape(cell.Text)}) Tj ET")) + "\n";

            var length = PdfEncoding.GetByteCount(content);

            objects.Add(
                $"<< /Length {length} >>\nstream\n" +
                content +
                "endstream");
        }

        using var stream = new MemoryStream();

        void Write(string value)
        {
            stream.Write(PdfEncoding.GetBytes(value));
        }

        Write("%PDF-1.4\n%âãÏÓ\n");

        var offsets = new List<long> { 0 };

        for (var index = 0; index < objects.Count; index++)
        {
            offsets.Add(stream.Position);

            Write(
                $"{index + 1} 0 obj\n" +
                objects[index] +
                "\nendobj\n");
        }

        var crossReferenceOffset = stream.Position;

        Write($"xref\n0 {objects.Count + 1}\n");
        Write("0000000000 65535 f \n");

        foreach (var offset in offsets.Skip(1))
        {
            Write(
                offset.ToString("D10", CultureInfo.InvariantCulture) +
                " 00000 n \n");
        }

        Write(
            $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\n" +
            "startxref\n" +
            crossReferenceOffset.ToString(CultureInfo.InvariantCulture) +
            "\n%%EOF\n");

        return stream.ToArray();
    }

    private static string Escape(string text)
    {
        return text
            .Replace("\\", "\\\\")
            .Replace("(", "\\(")
            .Replace(")", "\\)");
    }

    private sealed record PdfText(int X, int Y, string Text);
}