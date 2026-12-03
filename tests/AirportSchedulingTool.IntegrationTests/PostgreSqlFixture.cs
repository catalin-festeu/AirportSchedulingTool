using Testcontainers.PostgreSql;

namespace AirportSchedulingTool.IntegrationTests
{
    [CollectionDefinition(nameof(PostgreSqlFixture))]
    public sealed class PostgreSqlCollection : ICollectionFixture<PostgreSqlFixture> { }

    public sealed class PostgreSqlFixture : IAsyncLifetime
    {
        private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

        public string ConnectionString => _postgres.GetConnectionString();
        public Task InitializeAsync() => _postgres.StartAsync();
        public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();
    }
}
