using Hospital.Infrastructure.Seeding;
using Xunit;

namespace Hospital.Tests;

public sealed class DisposableDatabaseTargetTests
{
    [Fact]
    public void IsExactTarget_AcceptsOnlyAuthorizedDatabaseAndServer()
    {
        const string database = "clinicdb";
        const string server = "clinicdb.databaseasp.net";
        Assert.True(DisposableDatabaseTarget.IsExactTarget("Server=tcp:clinicdb.databaseasp.net,1433;Database=clinicdb;User ID=demo;Password=not-a-secret;Encrypt=True;", database, server));
        Assert.False(DisposableDatabaseTarget.IsExactTarget("Server=tcp:clinicdb.databaseasp.net,1433;Database=other;User ID=demo;Password=x;", database, server));
        Assert.False(DisposableDatabaseTarget.IsExactTarget("Server=tcp:other.databaseasp.net,1433;Database=clinicdb;User ID=demo;Password=x;", database, server));
        Assert.False(DisposableDatabaseTarget.IsExactTarget(null, database, server));
        // No configured expectation means no target is authorized.
        Assert.False(DisposableDatabaseTarget.IsExactTarget("Server=tcp:clinicdb.databaseasp.net,1433;Database=clinicdb;User ID=demo;Password=x;", null, null));
    }

    [Theory]
    [InlineData("clinicdb.databaseasp.net", "clinicdb", true)]
    [InlineData("tcp:clinicdb.databaseasp.net,1433", "clinicdb", true)]
    [InlineData("internal-sql-alias", "clinicdb", false)]
    [InlineData("clinicdb.databaseasp.net", "other", false)]
    public void RuntimeIdentity_RequiresLocalEndpointAndExactCatalog(string dataSource, string database, bool expected)
    {
        Assert.Equal(expected, DisposableDatabaseTarget.IsExactTarget(dataSource, database, "clinicdb", "clinicdb.databaseasp.net"));
    }
}
