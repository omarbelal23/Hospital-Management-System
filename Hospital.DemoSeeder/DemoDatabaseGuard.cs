using Microsoft.Data.SqlClient;

namespace Hospital.DemoSeeder;

public static class DemoDatabaseGuard
{
    public static SqlConnectionStringBuilder Validate(string? environment, string? connectionString, bool isReset, bool resetConfirmed)
    {
        if (environment is not ("Development" or "Demo") || string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Demo commands require a Development/Demo environment and an explicit connection string.");
        SqlConnectionStringBuilder sql;
        try { sql = new SqlConnectionStringBuilder(connectionString); }
        catch { throw new InvalidOperationException("Demo connection string is invalid."); }
        var host = sql.DataSource.Split(',', 2)[0].Split('\\', 2)[0].Trim();
        var isLocal = host is "." or "(local)" or "localhost" or "127.0.0.1" or "::1" ||
            string.Equals(host, Environment.MachineName, StringComparison.OrdinalIgnoreCase);
        if (!isLocal || !sql.InitialCatalog.StartsWith("MediCoreDemo_", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Demo commands require a local SQL Server and a database named MediCoreDemo_<label>.");
        if (isReset && !resetConfirmed) throw new InvalidOperationException("Reset requires explicit confirmation.");
        return sql;
    }
}
