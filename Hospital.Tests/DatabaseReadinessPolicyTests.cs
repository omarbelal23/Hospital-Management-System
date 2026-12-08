using Hospital.API.Health;
using Xunit;

namespace Hospital.Tests;

public sealed class DatabaseReadinessPolicyTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, true)]
    public void IsReady_RequiresConnectionAndNoPendingMigrations(bool canConnect, bool hasPendingMigrations, bool expected)
    {
        Assert.Equal(expected, DatabaseReadinessPolicy.IsReady(canConnect, hasPendingMigrations));
    }
}
