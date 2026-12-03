using Npgsql;
using Testcontainers.PostgreSql;

namespace AirportSchedulingTool.IntegrationTests
{
    [CollectionDefinition(Name)]
    public class PostgreSqlCollection : ICollectionFixture<PostgreSqlFixture>
    {
        public const string Name = "PostgreSQL";
    }

    public class PostgreSqlFixture : IAsyncLifetime
    {
        private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18").Build();

        public Task InitializeAsync() => _container.StartAsync();

        public async Task DisposeAsync() => await _container.DisposeAsync();

        public async Task<TestDatabase> CreateDatabaseAsync()
        {
            var databaseName = $"airport_tests_{Guid.NewGuid():N}";

            await using var connection = new NpgsqlConnection(GetAdminConnectionString());
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", connection);
            await command.ExecuteNonQueryAsync();

            var connectionString = new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
            {
                Database = databaseName,
                Pooling = false
            }.ConnectionString;

            return new TestDatabase(databaseName, connectionString, GetAdminConnectionString());
        }

        private string GetAdminConnectionString() =>
            new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
            {
                Database = "postgres",
                Pooling = false
            }.ConnectionString;
    }

    public class TestDatabase(
        string name, string connectionString, string adminConnectionString) : IAsyncDisposable
    {
        public string ConnectionString { get; } = connectionString;

        public async ValueTask DisposeAsync()
        {
            await using var connection = new NpgsqlConnection(adminConnectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{name}\"", connection);
            await command.ExecuteNonQueryAsync();
        }
    }
}
