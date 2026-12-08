using Hospital.Infrastructure.Seeding;
using Xunit;

namespace Hospital.Tests;

public sealed class DisposableDatabaseTargetTests
{
    [Fact]
    public void IsExactTarget_AcceptsOnlyAuthorizedDatabaseAndServer()
    {
        Assert.True(DisposableDatabaseTarget.IsExactTarget("Server=tcp:db83533.databaseasp.net,1433;Database=db83533;User ID=demo;Password=not-a-secret;Encrypt=True;"));
        Assert.False(DisposableDatabaseTarget.IsExactTarget("Server=tcp:db83533.databaseasp.net,1433;Database=other;User ID=demo;Password=x;"));
        Assert.False(DisposableDatabaseTarget.IsExactTarget("Server=tcp:other.databaseasp.net,1433;Database=db83533;User ID=demo;Password=x;"));
        Assert.False(DisposableDatabaseTarget.IsExactTarget(null));
    }

    [Theory]
    [InlineData("db83533.databaseasp.net", "db83533", true)]
    [InlineData("tcp:db83533.databaseasp.net,1433", "db83533", true)]
    [InlineData("internal-sql-alias", "db83533", false)]
    [InlineData("db83533.databaseasp.net", "other", false)]
    public void RuntimeIdentity_RequiresLocalEndpointAndExactCatalog(string dataSource, string database, bool expected)
    {
        Assert.Equal(expected, DisposableDatabaseTarget.IsExactTarget(dataSource, database));
    }
}
