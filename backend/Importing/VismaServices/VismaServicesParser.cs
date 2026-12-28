using System.Text.RegularExpressions;
using SeconSbtiBackend.Importing.Visma;

namespace SeconSbtiBackend.Importing.VismaServices;

/// <summary>
/// Reads a Resultatrapport exported from Visma: one amount per account for the whole period.
/// Every subtotal and result line is compared with the accounts above it, so a row that is missed or misread is noticed.
/// </summary>
public static class VismaServicesParser
{
    private const string ReportTitle = "Resultatrapport";
    private const string PeriodLabel = "Perioden";
    private const string SubtotalPrefix = "S:a ";
    private const decimal Tolerance = 0.01m;

    // Visma prints the hierarchy as columns: A = section, B = group, C = account.
    private const int MaxDepth = 3;

    private static readonly Regex AccountNumberPattern = new(@"^\d{4}$");

    public static ParsedVismaServicesFile Parse(Stream stream)
    {
        var rows = VismaSheet.ReadRows(stream);
        var headerIndex = rows.FindIndex(row => row.Has(PeriodLabel));

        // Without the column header, read up to the first blank row, so that e.g. a huvudbok gets the "wrong report" message.
        var header = VismaReportHeader.Parse(headerIndex >= 0
            ? rows.GetRange(0, headerIndex)
            : rows.TakeWhile(row => !row.IsBlank).ToList());

        if (header.Title != ReportTitle)
        {
            throw new VismaFileFormatException(
                "Filen är inte en resultatrapport. Kontrollera att du har exporterat rätt rapport från Visma.");
        }

        if (headerIndex < 0)
        {
            throw new VismaFileFormatException($"Kolumnen '{PeriodLabel}' saknas i filen.");
        }

        if (header.PeriodFrom is not DateOnly periodFrom || header.PeriodTo is not DateOnly periodTo)
        {
            throw new VismaFileFormatException(
                "Rapportperioden saknas eller är ogiltig. Exportera filen med en angiven period.");
        }

        if (periodFrom > periodTo)
        {
            throw new VismaFileFormatException(
                "Rapportperiodens startdatum måste vara före eller samma dag som slutdatumet.");
        }

        var file = new ParsedVismaServicesFile
        {
            Company = header.Company,
            ResultUnit = header.ResultUnit,
            IsPreliminary = header.IsPreliminary,
            PrintedAt = header.PrintedAt,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo
        };

        ReadBody(rows.Skip(headerIndex + 1), LocateColumns(rows[headerIndex]), file);

        if (file.Accounts.Count == 0)
        {
            throw new VismaFileFormatException("Filen innehåller inget konto.");
        }

        return file;
    }

    // The report can have more value columns, e.g. "Period fg år", so the amount column is found by its label.
    private static ColumnMap LocateColumns(SheetRow headerRow)
    {
        var labelled = Enumerable.Range(0, headerRow.Cells.Length)
            .Where(column => headerRow.Text(column) is not null)
            .ToList();

        return new ColumnMap(
            Amount: labelled.First(column => headerRow.Text(column) == PeriodLabel),
            FirstValue: labelled[0]);
    }

    private static void ReadBody(IEnumerable<SheetRow> rows, ColumnMap columns, ParsedVismaServicesFile file)
    {
        var openHeadings = new List<Heading>();
        var accountNumbers = new HashSet<string>();
        var total = 0m;

        foreach (var row in rows.Where(row => !row.IsBlank))
        {
            var column = Enumerable.Range(0, columns.FirstValue).FirstOrDefault(index => row.Text(index) is not null, -1);

            if (column is < 0 or >= MaxDepth)
            {
                file.Issues.Add(new ParsedResultIssue(row.Number, ParsedResultIssueCodes.UnknownRow));
                continue;
            }

            var text = row.Text(column)!;
            var depth = column + 1;
            var amount = row.AmountOrNull(columns.Amount);

            if (AccountNumberPattern.IsMatch(text))
            {
                if (!accountNumbers.Add(text))
                {
                    file.Issues.Add(new ParsedResultIssue(row.Number, ParsedResultIssueCodes.DuplicateAccount));
                }

                // An account counts towards every open heading to the left of it. Under e.g. Avskrivningar there is
                // no group, so the accounts are printed one column further left.
                foreach (var heading in openHeadings.Where(heading => heading.Depth < depth))
                {
                    heading.Sum += amount ?? 0;
                }

                total += amount ?? 0;
                file.Accounts.Add(new ParsedResultAccount(text, NameAfter(row, column, columns), amount ?? 0));
            }
            else if (text.StartsWith(SubtotalPrefix))
            {
                // A subtotal is printed one column to the right of its heading. The texts can differ, e.g.
                // "Rörelsens kostnader" and "S:a Rörelsens kostnader inkl råvaror mm", so they are matched by column.
                CloseHeadings(openHeadings, downToDepth: depth - 1, file);

                if (openHeadings.LastOrDefault() is not { } heading || heading.Depth != depth - 1)
                {
                    file.Issues.Add(new ParsedResultIssue(row.Number, ParsedResultIssueCodes.SubtotalWithoutHeading));
                    continue;
                }

                openHeadings.Remove(heading);

                if (Differs(heading.Sum, amount))
                {
                    file.Issues.Add(new ParsedResultIssue(row.Number, ParsedResultIssueCodes.SubtotalMismatch));
                }
            }
            else if (amount is null)
            {
                CloseHeadings(openHeadings, downToDepth: depth - 1, file);
                openHeadings.Add(new Heading(depth, row.Number));
            }
            else if (depth == 1)
            {
                // Result lines, e.g. Bruttovinst, are the sum of every account so far. They can be printed inside an open section.
                if (Differs(total, amount))
                {
                    file.Issues.Add(new ParsedResultIssue(row.Number, ParsedResultIssueCodes.ResultLineMismatch));
                }
            }
            else
            {
                file.Issues.Add(new ParsedResultIssue(row.Number, ParsedResultIssueCodes.UnknownRow));
            }
        }

        CloseHeadings(openHeadings, downToDepth: 0, file);
    }

    // A heading should have been closed by its subtotal before the next heading at the same level.
    private static void CloseHeadings(List<Heading> openHeadings, int downToDepth, ParsedVismaServicesFile file)
    {
        foreach (var heading in openHeadings.Where(heading => heading.Depth > downToDepth))
        {
            file.Issues.Add(new ParsedResultIssue(heading.RowNumber, ParsedResultIssueCodes.HeadingWithoutSubtotal));
        }

        openHeadings.RemoveAll(heading => heading.Depth > downToDepth);
    }

    // The name column has no label, so the name is the first text after the account number.
    private static string NameAfter(SheetRow row, int accountColumn, ColumnMap columns) =>
        Enumerable.Range(0, columns.FirstValue)
            .Where(column => column > accountColumn)
            .Select(row.Text)
            .FirstOrDefault(text => text is not null) ?? "";

    private static bool Differs(decimal expected, decimal? amount) =>
        Math.Abs(expected - (amount ?? 0)) > Tolerance;

    private record ColumnMap(int Amount, int FirstValue);

    private sealed class Heading(int depth, int rowNumber)
    {
        public int Depth { get; } = depth;
        public int RowNumber { get; } = rowNumber;
        public decimal Sum { get; set; }
    }
}
