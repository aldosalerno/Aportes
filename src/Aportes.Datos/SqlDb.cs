using System.Data.Odbc;
using System.Text.RegularExpressions;

namespace Aportes.Datos;

public static class SqlDb
{
    public static bool EsPlaceholder(string? connectionString)
        => string.IsNullOrWhiteSpace(connectionString)
           || connectionString.Contains("PLACEHOLDER", StringComparison.OrdinalIgnoreCase);

    public static OdbcConnection CreateConnection(string connectionString)
        => new(Normalize(connectionString));

    public static string Normalize(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string vacía.");
        }

        if (connectionString.Contains("Driver=", StringComparison.OrdinalIgnoreCase))
        {
            return connectionString;
        }

        var server = ReadValue(connectionString, "Server") ?? ReadValue(connectionString, "Data Source");
        var database = ReadValue(connectionString, "Database") ?? ReadValue(connectionString, "Initial Catalog");
        var user = ReadValue(connectionString, "User ID") ?? ReadValue(connectionString, "Uid");
        var password = ReadValue(connectionString, "Password") ?? ReadValue(connectionString, "Pwd");

        if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(database))
        {
            throw new InvalidOperationException("Connection string inválida: faltan Server/Database.");
        }

        return $"Driver={{ODBC Driver 18 for SQL Server}};Server={server};Database={database};Uid={user};Pwd={password};TrustServerCertificate=yes;Encrypt=no;";
    }

    public static bool FaltaCredencial(string? connectionString)
    {
        if (EsPlaceholder(connectionString))
        {
            return true;
        }

        var n = Normalize(connectionString!);
        return n.Contains("Uid=;", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Pwd=;", StringComparison.OrdinalIgnoreCase)
            || Regex.IsMatch(n, @"Uid=\s*;", RegexOptions.IgnoreCase)
            || Regex.IsMatch(n, @"Pwd=\s*;", RegexOptions.IgnoreCase);
    }

    private static string? ReadValue(string cs, string key)
    {
        foreach (var part in cs.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var idx = part.IndexOf('=');
            if (idx <= 0)
            {
                continue;
            }

            var k = part[..idx].Trim();
            if (k.Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                return part[(idx + 1)..].Trim();
            }
        }

        return null;
    }
}
