using Microsoft.Data.SqlClient;

namespace Hospital.Infrastructure.Seeding;

/// <summary>
/// Guards release tooling against pointing at the wrong database. The expected database and
/// endpoint come from configuration (Release:ExpectedDatabaseName / Release:ExpectedServerName)
/// instead of being compiled into the application.
/// </summary>
public static class DisposableDatabaseTarget
{
    public static bool IsExactTarget(string? connectionString, string? expectedDatabaseName, string? expectedServerName)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return false;
        try
        {
            var connection = new SqlConnectionStringBuilder(connectionString);
            return IsExactTarget(connection.DataSource, connection.InitialCatalog, expectedDatabaseName, expectedServerName);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>
    /// Validates the configured MonsterASP Local Access endpoint and database catalog.
    /// SERVERPROPERTY('ServerName') is deliberately not used here: MonsterASP may route this
    /// hostname to a SQL Server whose internal instance name differs from the endpoint.
    /// </summary>
    public static bool IsExactTarget(string? dataSource, string? databaseName, string? expectedDatabaseName, string? expectedServerName)
    {
        if (string.IsNullOrWhiteSpace(dataSource) || string.IsNullOrWhiteSpace(databaseName)
            || string.IsNullOrWhiteSpace(expectedDatabaseName) || string.IsNullOrWhiteSpace(expectedServerName)) return false;

        var host = dataSource.Trim().TrimStart("tcp:".ToCharArray()).Split(',')[0].Trim().TrimEnd('.');
        return string.Equals(databaseName.Trim(), expectedDatabaseName.Trim(), StringComparison.OrdinalIgnoreCase) &&
               string.Equals(host, expectedServerName.Trim().TrimStart("tcp:".ToCharArray()).Split(',')[0].Trim().TrimEnd('.'), StringComparison.OrdinalIgnoreCase);
    }
}
