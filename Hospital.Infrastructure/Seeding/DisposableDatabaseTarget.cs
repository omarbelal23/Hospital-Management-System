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
            var host = connection.DataSource.Trim().TrimStart("tcp:".ToCharArray()).Split(',')[0].Trim().TrimEnd('.');
            return string.Equals(connection.InitialCatalog, "db83533", StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(host, "db83533.databaseasp.net", StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
