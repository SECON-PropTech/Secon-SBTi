using System.Diagnostics.CodeAnalysis;

namespace SeconSbtiBackend.Validation;

public static class ExcelText
{
    // Stops text from being read as a formula when pasted into Excel.
    [return: NotNullIfNotNull(nameof(value))]
    public static string? Escape(string? value) =>
        value is { Length: > 0 } && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r'
            ? "'" + value
            : value;
}