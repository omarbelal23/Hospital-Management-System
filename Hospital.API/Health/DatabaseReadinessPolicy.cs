namespace Hospital.API.Health;

public static class DatabaseReadinessPolicy
{
    public static bool IsReady(bool canConnect, bool hasPendingMigrations) => canConnect && !hasPendingMigrations;
}
