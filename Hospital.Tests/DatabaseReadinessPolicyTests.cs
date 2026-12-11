using Hospital.API.Health;
using Xunit;

namespace Hospital.Tests;

public sealed class DatabaseReadinessPolicyTests
{
    [Theory]
    [InlineData(false, false, true, false)]
    [InlineData(true, true, true, false)]
    [InlineData(false, true, true, false)]
    [InlineData(true, false, false, false)]
    [InlineData(true, false, true, true)]
    public void IsReady_RequiresConnectionNoPendingMigrationsAndEmailProvider(bool canConnect, bool hasPendingMigrations, bool emailProviderConfigured, bool expected)
    {
        Assert.Equal(expected, DatabaseReadinessPolicy.IsReady(canConnect, hasPendingMigrations, emailProviderConfigured));
    }
}
