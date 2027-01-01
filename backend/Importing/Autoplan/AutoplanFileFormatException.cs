namespace SeconSbtiBackend.Importing.Autoplan;

/// <summary>
/// The file cannot be read as an Autoplan driver statement.
/// </summary>
public class AutoplanFileFormatException(string message) : Exception(message);

/// <summary>
/// The PDF has no readable text and needs a text-based replacement.
/// </summary>
public sealed class AutoplanScannedPdfException(string message)
    : AutoplanFileFormatException(message);