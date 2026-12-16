using RestWithASPNET10Erudio.Configurations;

namespace RestWithASPNET10Erudio.Tests.IntegrationTests.Tools;

public class SqlServerFixture : IAsyncLifetime
{
    public string ConnectionString { get; private set; } = string.Empty;

    public Task InitializeAsync()
    {
        ConnectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__SQLConnection")
            ?? throw new InvalidOperationException(
                "ConnectionStrings__SQLConnection was not found.");

        EvolveConfig.ExecuteMigrations(ConnectionString);

        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }
}