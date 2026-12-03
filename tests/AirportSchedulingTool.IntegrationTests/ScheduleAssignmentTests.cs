using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Errors;
using AirportSchedulingTool.Application.Services;
using AirportSchedulingTool.Application.Validators;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using AirportSchedulingTool.Infrastructure;
using AirportSchedulingTool.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

namespace AirportSchedulingTool.IntegrationTests
{
    [Collection(PostgreSqlCollection.Name)]
    public class ScheduleAssignmentTests(PostgreSqlFixture postgres) : IAsyncLifetime
    {
        private TestDatabase _database = null!;

        private static readonly DateTimeOffset Departure = new(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
        private static readonly DateTimeOffset Arrival = Departure.AddHours(1);

        public async Task InitializeAsync()
        {
            _database = await postgres.CreateDatabaseAsync();
            await using var db = CreateContext();
            await db.Database.MigrateAsync();
        }

        public async Task DisposeAsync()
        {
            await _database.DisposeAsync();
        }

        [Fact]
        public async Task CreateAsync_TwoRequestsPassAvailabilityCheck_OnlyOneAssignmentCommits()
        {
            // Arrange
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var token = timeout.Token;
            var (flight, aircraft) = await SeedFlightAndAircraftAsync(token);
            var gate = new ConcurrentSaveGate();
            await using var firstDb = CreateContext(gate);
            await using var secondDb = CreateContext(gate);
            var first = CreateService(firstDb);
            var second = CreateService(secondDb);
            var command = new CreateScheduleCommand(flight.Id, aircraft.Id, Departure, Arrival);

            // Act
            var results = await Task.WhenAll(first.CreateAsync(command, token), second.CreateAsync(command, token));

            // Assert
            var success = Assert.Single(results, result => result.IsSuccess);
            var conflict = Assert.Single(results, result => result.IsFailure);
            Assert.Equal(ScheduleErrors.ConcurrentModification, conflict.Error);
            await using var readDb = CreateContext();
            var savedSchedule = await readDb.FlightSchedules.SingleAsync(token);
            Assert.Equal(success.Value, savedSchedule.Id);
        }

        [Fact]
        public async Task UpdateAsync_TwoRequestsEditSameSchedule_OnlyOneEditCommits()
        {
            // Arrange
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var token = timeout.Token;
            var (flight, aircraft) = await SeedFlightAndAircraftAsync(token);
            await using var seedDb = CreateContext();
            var schedule = new FlightSchedule(flight.Id, aircraft, Departure, Arrival);
            seedDb.FlightSchedules.Add(schedule);
            await seedDb.SaveChangesAsync(token);

            var gate = new ConcurrentSaveGate();
            await using var firstDb = CreateContext(gate);
            await using var secondDb = CreateContext(gate);
            var firstCommand = new UpdateScheduleCommand(schedule.Id, aircraft.Id, Departure, Arrival.AddMinutes(10));
            var secondCommand = firstCommand with { Arrival = Arrival.AddMinutes(20) };

            // Act
            var results = await Task.WhenAll(
                CreateService(firstDb).UpdateAsync(firstCommand, token),
                CreateService(secondDb).UpdateAsync(secondCommand, token));

            // Assert
            Assert.Single(results, result => result.IsSuccess);
            var conflict = Assert.Single(results, result => result.IsFailure);
            Assert.Equal(ScheduleErrors.ConcurrentModification, conflict.Error);
            await using var readDb = CreateContext();
            var savedSchedule = await readDb.FlightSchedules.SingleAsync(token);
            Assert.Equal(results[0].IsSuccess ? firstCommand.Arrival : secondCommand.Arrival, savedSchedule.ArrivalUtc);
        }

        [Fact]
        public async Task CreateAndUpdateAsync_EnforceTurnaroundAndIgnoreCanceledAssignments()
        {
            // Arrange
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var token = timeout.Token;
            var (flight, aircraft) = await SeedFlightAndAircraftAsync(token);
            await using var db = CreateContext();
            var service = CreateService(db);
            var command = new CreateScheduleCommand(flight.Id, aircraft.Id, Departure, Arrival);

            // Act
            var first = await service.CreateAsync(command, token);
            Assert.True(first.IsSuccess);

            var before = command with { Departure = Departure.AddHours(-2), Arrival = Departure.AddMinutes(-29) };
            var beforeConflict = await service.CreateAsync(before, token);
            var beforeBoundary = await service.CreateAsync(
                before with { Arrival = Departure.AddMinutes(-30) }, token);

            var after = command with { Departure = Arrival.AddMinutes(29), Arrival = Arrival.AddHours(2) };
            var afterConflict = await service.CreateAsync(after, token);
            var next = await service.CreateAsync(after with { Departure = Arrival.AddMinutes(30) }, token);
            Assert.True(next.IsSuccess);

            var update = new UpdateScheduleCommand(next.Value, aircraft.Id, after.Departure, after.Arrival);
            var updateConflict = await service.UpdateAsync(update, token);

            // Simulate cancellation through the existing domain method.
            var firstSchedule = await db.FlightSchedules.SingleAsync(schedule => schedule.Id == first.Value, token);
            firstSchedule.Cancel();
            await db.SaveChangesAsync(token);
            var updateAfterCancellation = await service.UpdateAsync(update, token);

            // Assert
            Assert.Equal(ScheduleErrors.AircraftScheduleConflict, beforeConflict.Error);
            Assert.True(beforeBoundary.IsSuccess);
            Assert.Equal(ScheduleErrors.AircraftScheduleConflict, afterConflict.Error);
            Assert.Equal(ScheduleErrors.AircraftScheduleConflict, updateConflict.Error);
            Assert.True(updateAfterCancellation.IsSuccess);
        }

        private AirportDbContext CreateContext(params IInterceptor[] interceptors)
        {
            var options = new DbContextOptionsBuilder<AirportDbContext>()
                .UseNpgsql(_database.ConnectionString)
                .AddInterceptors(interceptors)
                .Options;

            return new AirportDbContext(options);
        }

        private static ScheduleService CreateService(AirportDbContext db) =>
            new(new ScheduleRepository(db), new FlightRepository(db), new AircraftRepository(db),
                new UnitOfWork(db), new TransactionManager(db), new CreateScheduleCommandValidator(), new UpdateScheduleCommandValidator(),
                new SearchSchedulesQueryValidator(), NullLogger<ScheduleService>.Instance);

        private async Task<(Flight Flight, Aircraft Aircraft)> SeedFlightAndAircraftAsync(CancellationToken token)
        {
            Assert.True(IataAirlineCode.TryCreate("RO", out var airlineCode));
            Assert.True(IataAirportCode.TryCreate("OTP", out var origin));
            Assert.True(IataAirportCode.TryCreate("LHR", out var destination));
            Assert.True(FlightNumber.TryCreate(airlineCode, "021", out var flightNumber));
            Assert.True(IataAircraftCode.TryCreate("738", out var aircraftCode));
            Assert.True(TailNumber.TryCreate("YR-ABC", out var tailNumber));
            var airline = new Airline(airlineCode, "TAROM");
            var flight = new Flight(airline.Id, flightNumber, origin, destination);
            var aircraft = new Aircraft("Boeing 737-800", aircraftCode, airline.Id, tailNumber, 189);

            await using var db = CreateContext();
            db.AddRange(airline, flight, aircraft);
            await db.SaveChangesAsync(token);
            return (flight, aircraft);
        }

        private class ConcurrentSaveGate : SaveChangesInterceptor
        {
            private readonly TaskCompletionSource _bothReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
            private int _readyCount;

            public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
                DbContextEventData eventData, InterceptionResult<int> result,
                CancellationToken cancellationToken = default)
            {
                if (Interlocked.Increment(ref _readyCount) == 2)
                {
                    _bothReady.SetResult();
                }

                await _bothReady.Task.WaitAsync(cancellationToken);
                return result;
            }
        }
    }
}
