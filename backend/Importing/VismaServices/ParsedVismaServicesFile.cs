namespace SeconSbtiBackend.Importing.VismaServices;

public class ParsedVismaServicesFile
{
    public string? Company { get; init; }
    public string? ResultUnit { get; init; }
    public bool IsPreliminary { get; init; }
    public DateTime? PrintedAt { get; init; }
    public required DateOnly PeriodFrom { get; init; }
    public required DateOnly PeriodTo { get; init; }
    public List<ParsedResultAccount> Accounts { get; } = [];
    public List<ParsedResultIssue> Issues { get; } = [];
}

/// <param name="Amount">As printed in the report, where costs are negative.</param>
public record ParsedResultAccount(string Number, string Name, decimal Amount);

public record ParsedResultIssue(int RowNumber, string Code);

public static class ParsedResultIssueCodes
{
    public const string SubtotalMismatch = "SubtotalMismatch";
    public const string SubtotalWithoutHeading = "SubtotalWithoutHeading";
    public const string HeadingWithoutSubtotal = "HeadingWithoutSubtotal";
    public const string ResultLineMismatch = "ResultLineMismatch";
    public const string DuplicateAccount = "DuplicateAccount";
    public const string UnknownRow = "UnknownRow";
}
