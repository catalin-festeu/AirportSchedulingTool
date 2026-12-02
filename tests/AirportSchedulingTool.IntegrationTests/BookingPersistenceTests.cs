using AirportSchedulingTool.Application;
using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Errors;
using AirportSchedulingTool.Application.Exceptions;
using AirportSchedulingTool.Application.Services;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using AirportSchedulingTool.Infrastructure;
using AirportSchedulingTool.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AirportSchedulingTool.IntegrationTests
{
    public sealed class BookingPersistenceTests : IAsyncLifetime
    {
        private DbContextOptions<AirportDbContext> _options = null!;

        public async Task InitializeAsync()
        {
            var connectionString = new NpgsqlConnectionStringBuilder(
                Environment.GetEnvironmentVariable(PostgreSqlFactAttribute.ConnectionStringVariable))
            {
                Database = $"airport_booking_tests_{Guid.NewGuid():N}",
                Pooling = false
            };

            _options = new DbContextOptionsBuilder<AirportDbContext>()
                .UseNpgsql(connectionString.ConnectionString)
                .Options;

            await using var db = CreateContext();
            await db.Database.MigrateAsync();
        }

        public async Task DisposeAsync()
        {
            await using var db = CreateContext();
            await db.Database.EnsureDeletedAsync();
        }

        [PostgreSqlFact]
        public async Task CreateAsync_TwoRequestsCompeteForLastSeat_SavesExactlyOneBooking()
        {
            // Arrange
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var token = timeout.Token;
            var scheduleId = await SeedScheduleAsync(TimeProvider.System.GetUtcNow().AddDays(1), token);
            var command = new CreateBookingCommand(scheduleId, 1);
            var saveGate = new SaveGate();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddApplication();
            services.AddScoped(_ => CreateContext());
            services.AddScoped<IScheduleRepository, ScheduleRepository>();
            services.AddScoped<IBookingRepository, BookingRepository>();
            services.AddScoped<IUnitOfWork>(provider =>
                new GatedUnitOfWork(new UnitOfWork(provider.GetRequiredService<AirportDbContext>()), saveGate));
            await using var provider = services.BuildServiceProvider();
            await using var firstScope = provider.CreateAsyncScope();
            await using var secondScope = provider.CreateAsyncScope();
            var firstService = firstScope.ServiceProvider.GetRequiredService<BookingService>();
            var secondService = secondScope.ServiceProvider.GetRequiredService<BookingService>();

            // Act
            var results = await Task.WhenAll(firstService.CreateAsync(command, token), secondService.CreateAsync(command, token));

            // Assert
            var success = Assert.Single(results, result => result.IsSuccess);
            var failure = Assert.Single(results, result => result.IsFailure);
            Assert.Equal(ScheduleErrors.ConcurrentModification, failure.Error);

            await using var db = CreateContext();
            var savedSchedule = await db.FlightSchedules.SingleAsync(row => row.Id == scheduleId, token);
            var bookingIds = await db.Bookings.Where(booking => booking.FlightScheduleId == scheduleId)
                .Select(booking => booking.Id).ToListAsync(token);
            var bookingId = Assert.Single(bookingIds);
            Assert.Equal(success.Value.Id, bookingId);
            Assert.Equal(0, savedSchedule.RemainingSeats);
        }

        [PostgreSqlFact]
        public async Task SaveChangesAsync_DuplicateConfirmationCode_LeavesInventoryUnchanged()
        {
            // Arrange
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var token = timeout.Token;
            var scheduleId = await SeedScheduleAsync(TimeProvider.System.GetUtcNow().AddDays(1), token, seatCapacity: 2);
            const string confirmationCode = "A1B2C3D4E5F6";
            await using (var seedDb = CreateContext())
            {
                var schedule = await seedDb.FlightSchedules.SingleAsync(row => row.Id == scheduleId, token);
                schedule.ReserveSeats(1);
                await new BookingRepository(seedDb).AddAsync(new Booking(scheduleId, 1, confirmationCode), token);
                await new UnitOfWork(seedDb).SaveChangesAsync(token);
            }

            await using var writeDb = CreateContext();
            var trackedSchedule = await new ScheduleRepository(writeDb).GetTrackedByIdAsync(scheduleId, token);
            Assert.NotNull(trackedSchedule);
            trackedSchedule.ReserveSeats(1);
            await new BookingRepository(writeDb).AddAsync(new Booking(scheduleId, 1, confirmationCode), token);

            // Act
            await Assert.ThrowsAsync<DuplicateBookingConfirmationCodeException>(
                () => new UnitOfWork(writeDb).SaveChangesAsync(token));

            // Assert
            await using var readDb = CreateContext();
            var savedSchedule = await readDb.FlightSchedules.SingleAsync(row => row.Id == scheduleId, token);
            Assert.Equal(1, savedSchedule.RemainingSeats);
            Assert.Equal(1, await readDb.Bookings.CountAsync(booking => booking.FlightScheduleId == scheduleId, token));
        }

        private AirportDbContext CreateContext() => new(_options);

        private async Task<Guid> SeedScheduleAsync(
            DateTimeOffset departure, CancellationToken cancellationToken, int seatCapacity = 1)
        {
            Assert.True(IataAirlineCode.TryCreate("RO", out var airlineCode));
            Assert.True(IataAirportCode.TryCreate("OTP", out var origin));
            Assert.True(IataAirportCode.TryCreate("LHR", out var destination));
            Assert.True(FlightNumber.TryCreate(airlineCode, "021", out var flightNumber));
            Assert.True(IataAircraftCode.TryCreate("738", out var aircraftCode));
            Assert.True(TailNumber.TryCreate("YR-ABC", out var tailNumber));
            var airline = new Airline(airlineCode, "TAROM");
            var flight = new Flight(airline.Id, flightNumber, origin, destination);
            var aircraft = new Aircraft("Boeing 737-800", aircraftCode, airline.Id, tailNumber, seatCapacity);
            var schedule = new FlightSchedule(flight.Id, aircraft, departure, departure.AddHours(3));

            await using var db = CreateContext();
            db.AddRange(airline, flight, aircraft, schedule);
            await db.SaveChangesAsync(cancellationToken);
            return schedule.Id;
        }

        private sealed class SaveGate
        {
            private readonly TaskCompletionSource _bothReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
            private int _readyCount;

            public Task WaitAsync(CancellationToken cancellationToken)
            {
                if (Interlocked.Increment(ref _readyCount) == 2)
                {
                    _bothReady.SetResult();
                }

                return _bothReady.Task.WaitAsync(cancellationToken);
            }
        }

        private sealed class GatedUnitOfWork(IUnitOfWork inner, SaveGate gate) : IUnitOfWork
        {
            public async Task SaveChangesAsync(CancellationToken cancellationToken)
            {
                await gate.WaitAsync(cancellationToken);
                await inner.SaveChangesAsync(cancellationToken);
            }
        }
    }

    public sealed class PostgreSqlFactAttribute : FactAttribute
    {
        public const string ConnectionStringVariable = "AIRPORT_TEST_POSTGRES";

        public PostgreSqlFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionStringVariable)))
            {
                Skip = $"Set {ConnectionStringVariable} to a PostgreSQL test server connection string with database creation access.";
            }
        }
    }
}
