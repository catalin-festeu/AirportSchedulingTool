using System.Net;
using System.Net.Http.Json;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Exceptions;
using AirportSchedulingTool.Application.Responses;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AirportSchedulingTool.IntegrationTests
{
    public class BookingPersistenceTests(PostgreSqlFixture postgres) : AirportApiTest(postgres)
    {
        [Fact]
        public async Task PostBooking_ConcurrentRequestsForLastSeat_CreatesOneBooking()
        {
            var schedule = await SeedScheduleAsync(seats: 1);
            var booking = new CreateBookingCommand(schedule.Id, 1);
            using var client = CreateClient(concurrentWrites: true);

            var firstRequest = client.PostAsJsonAsync("/api/bookings", booking);
            var secondRequest = client.PostAsJsonAsync("/api/bookings", booking);
            using var first = await firstRequest;
            using var second = await secondRequest;

            var winner = await AssertOneCommitAsync(first, second, HttpStatusCode.Created);
            var receipt = await winner.Content.ReadFromJsonAsync<BookingResponse>();
            Assert.NotNull(receipt);
            var saved = await Db.Bookings.AsNoTracking().SingleAsync();
            Assert.Equal(receipt.Id, saved.Id);
            Assert.Equal(schedule.Id, saved.FlightScheduleId);
            Assert.Equal(0, await Db.FlightSchedules.Select(row => row.RemainingSeats).SingleAsync());
        }

        [Fact]
        public async Task SaveChangesAsync_DuplicateConfirmationCode_RollsBackSeatReservation()
        {
            var schedule = await SeedScheduleAsync(seats: 2);
            const string code = "A1B2C3D4E5F6";
            schedule.ReserveSeats(1);
            Db.Bookings.Add(new Booking(schedule.Id, 1, code));
            await Db.SaveChangesAsync();

            schedule.ReserveSeats(1);
            Db.Bookings.Add(new Booking(schedule.Id, 1, code));
            await Assert.ThrowsAsync<DuplicateBookingConfirmationCodeException>(
                () => new UnitOfWork(Db).SaveChangesAsync(CancellationToken.None));

            Assert.Equal(1, await Db.FlightSchedules.Select(row => row.RemainingSeats).SingleAsync());
            Assert.Equal(1, await Db.Bookings.CountAsync());
        }
    }
}
