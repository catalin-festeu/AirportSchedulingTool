using AirportSchedulingTool.Api.Controllers;
using AirportSchedulingTool.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace AirportSchedulingTool.IntegrationTests
{
    public class AirportApiFactory(string containerConnection) : WebApplicationFactory<BookingsController>
    {
        // MigrateAsync creates this test's database on first use. The container owns its lifetime.
        private readonly string _connectionString = new NpgsqlConnectionStringBuilder(containerConnection)
        {
            Database = $"test_{Guid.NewGuid():N}",
            Pooling = false
        }.ConnectionString;

        protected override IHost CreateHost(IHostBuilder builder)
        {
            // AddInfrastructure reads the setting before Program calls Build().
            builder.ConfigureHostConfiguration(config => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:AirportDb"] = _connectionString }));
            return base.CreateHost(builder);
        }

        public WebApplicationFactory<BookingsController> WithConcurrentWrites()
        {
            var barrier = new ConcurrentSaveInterceptor();
            return WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.ConfigureDbContext<AirportDbContext>(options => options.AddInterceptors(barrier))));
        }
    }
}
