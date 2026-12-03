using System.Net;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Errors;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AirportSchedulingTool.IntegrationTests
{
    [Collection(nameof(PostgreSqlFixture))]
    public abstract class AirportApiTest(PostgreSqlFixture postgres) : IAsyncLifetime
    {
        private readonly AirportApiFactory _factory = new(postgres.ConnectionString);
        private AsyncServiceScope _scope;

        protected AirportDbContext Db => _scope.ServiceProvider.GetRequiredService<AirportDbContext>();

        public async Task InitializeAsync()
        {
            _scope = _factory.Services.CreateAsyncScope();
            await Db.Database.MigrateAsync();
        }

        public async Task DisposeAsync()
        {
            await _scope.DisposeAsync();
            await _factory.DisposeAsync();
        }

        protected HttpClient CreateClient(bool concurrentWrites = false)
        {
            var host = concurrentWrites ? _factory.WithConcurrentWrites() : _factory;
            return host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        }

        protected async Task<CreateScheduleCommand> SeedFlightAsync(int seats = 1)
        {
            var (flight, aircraft) = PostgreSqlTestData.AddFlightAndAircraft(Db, seats);
            await Db.SaveChangesAsync();
            var departure = TomorrowUtc();
            return new CreateScheduleCommand(flight.Id, aircraft.Id, departure, departure.AddHours(1));
        }

        protected async Task<FlightSchedule> SeedScheduleAsync(int seats = 1)
        {
            var (flight, aircraft) = PostgreSqlTestData.AddFlightAndAircraft(Db, seats);
            var departure = TomorrowUtc();
            var schedule = new FlightSchedule(flight.Id, aircraft, departure, departure.AddHours(1));
            Db.FlightSchedules.Add(schedule);
            await Db.SaveChangesAsync();
            return schedule;
        }

        private static DateTimeOffset TomorrowUtc() => new(DateTime.UtcNow.Date.AddDays(1), TimeSpan.Zero);

        protected static async Task<HttpResponseMessage> AssertOneCommitAsync(
            HttpResponseMessage first, HttpResponseMessage second, HttpStatusCode expected)
        {
            HttpResponseMessage[] responses = [first, second];
            var winner = Assert.Single(responses, response => response.StatusCode == expected);
            var loser = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
            await ApiResponseAssertions.AssertConflictAsync(loser, ScheduleErrors.ConcurrentModification);
            return winner;
        }
    }
}
