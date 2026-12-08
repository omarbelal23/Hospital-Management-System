using Microsoft.Data.SqlClient;

namespace Hospital.Infrastructure.Seeding;

public static class DisposableDatabaseTarget
{
    public static bool IsExactTarget(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return false;
        try
        {
            var connection = new SqlConnectionStringBuilder(connectionString);
            return IsExactTarget(connection.DataSource, connection.InitialCatalog);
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
    public static bool IsExactTarget(string? dataSource, string? databaseName)
    {
        if (string.IsNullOrWhiteSpace(dataSource) || string.IsNullOrWhiteSpace(databaseName)) return false;

        var host = dataSource.Trim().TrimStart("tcp:".ToCharArray()).Split(',')[0].Trim().TrimEnd('.');
        return string.Equals(databaseName, "db83533", StringComparison.OrdinalIgnoreCase) &&
               string.Equals(host, "db83533.databaseasp.net", StringComparison.OrdinalIgnoreCase);
    }
}
