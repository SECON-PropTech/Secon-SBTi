using System.Net.Sockets;
using Npgsql;

namespace SeconSbtiBackend.Data;

/// <summary>
/// Startup check that the database can be reached, so a stopped PostgreSQL or a wrong
/// connection string gives one clear message instead of errors on the first request.
/// </summary>
public static class DatabaseConnectionCheck
{
    private const string SettingsHint =
        "The connection string is read from \"ConnectionStrings:DefaultConnection\" in backend/appsettings.Development.json.";

    /// <summary>
    /// Opens and closes one connection. Returns null if it worked, otherwise an explanation of what is wrong.
    /// </summary>
    public static async Task<string?> GetConnectionErrorAsync(string? connectionString, string environmentName)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return $"""
                Cannot start: no database connection string was found.
                  Copy backend/appsettings.Development.json.example to backend/appsettings.Development.json and fill in your database details.
                  Current environment is "{environmentName}". appsettings.Development.json is only read when the environment is "Development".
                """;
        }

        try
        {
            _ = new NpgsqlConnectionStringBuilder(connectionString);
        }
        catch (ArgumentException)
        {
            return $"""
                Cannot start: the database connection string is not valid.
                  Check the setting names and connection string format.
                  {SettingsHint}
                """;
        }

        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            return null;
        }
        catch (Exception ex)
        {
            // Exception text and connection values can contain secrets.
            return $"""
                Cannot start: the database could not be reached.
                  Reason: {Explain(ex)}
                  {SettingsHint}
                """;
        }
    }

    private static string Explain(Exception ex)
    {
        if (ex is PostgresException postgresError)
        {
            return postgresError.SqlState switch
            {
                PostgresErrorCodes.InvalidPassword =>
                    "Wrong database username or password. Check the configured credentials.",
                PostgresErrorCodes.InvalidCatalogName =>
                    "The configured database does not exist. Create it and run the SQL in infrastructure/migrations.",
                _ => "PostgreSQL rejected the connection. Check the database settings.",
            };
        }

        var socketError = FindInnerException<SocketException>(ex)?.SocketErrorCode;

        if (socketError == SocketError.ConnectionRefused)
        {
            return "The database server is not accepting connections. Check that PostgreSQL is running and verify Host and Port.";
        }

        if (socketError == SocketError.HostNotFound)
        {
            return "The database host could not be found. Check Host in the connection settings.";
        }

        if (FindInnerException<TimeoutException>(ex) is not null)
        {
            return "The database connection timed out. Check the server and network connection.";
        }

        return "The database connection failed. Check the database settings and network connection.";
    }

    // Npgsql often wraps the real cause (e.g. a SocketException) in an NpgsqlException
    private static T? FindInnerException<T>(Exception? ex) where T : Exception
    {
        while (ex is not null)
        {
            if (ex is T match)
            {
                return match;
            }

            ex = ex.InnerException;
        }

        return null;
    }
}
