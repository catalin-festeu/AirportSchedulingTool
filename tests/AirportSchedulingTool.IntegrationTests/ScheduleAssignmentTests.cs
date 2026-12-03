using System.Net;
using System.Net.Http.Json;
using AirportSchedulingTool.Api.Requests;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Errors;
using Microsoft.EntityFrameworkCore;

namespace AirportSchedulingTool.IntegrationTests
{
    public sealed class ScheduleAssignmentTests(PostgreSqlFixture postgres) : AirportApiTest(postgres)
    {
        private const string Schedules = "/api/schedules";

        [Fact]
        public async Task PostSchedule_ConcurrentRequestsForSameAircraftAndSlot_CreatesOneSchedule()
        {
            var assignment = await SeedFlightAsync();
            using var client = CreateClient(concurrentWrites: true);

            var firstRequest = client.PostAsJsonAsync(Schedules, assignment);
            var secondRequest = client.PostAsJsonAsync(Schedules, assignment);
            using var first = await firstRequest;
            using var second = await secondRequest;

            var winner = await AssertOneCommitAsync(first, second, HttpStatusCode.Created);
            var id = await winner.Content.ReadFromJsonAsync<Guid>();
            Assert.Equal(id, await Db.FlightSchedules.Select(schedule => schedule.Id).SingleAsync());
        }

        [Fact]
        public async Task PutSchedule_ConcurrentArrivalChanges_PersistsWinningArrival()
        {
            var schedule = await SeedScheduleAsync();
            var path = $"{Schedules}/{schedule.Id}";
            var earlier = new UpdateScheduleRequest(schedule.AircraftId, schedule.DepartureUtc, schedule.ArrivalUtc.AddMinutes(10));
            var later = earlier with { Arrival = earlier.Arrival.AddMinutes(10) };
            using var client = CreateClient(concurrentWrites: true);

            var firstRequest = client.PutAsJsonAsync(path, earlier);
            var secondRequest = client.PutAsJsonAsync(path, later);
            using var first = await firstRequest;
            using var second = await secondRequest;

            var winner = await AssertOneCommitAsync(first, second, HttpStatusCode.NoContent);
            var expected = winner == first ? earlier.Arrival : later.Arrival;
            Assert.Equal(expected, await Db.FlightSchedules.Select(row => row.ArrivalUtc).SingleAsync());
        }

        [Theory]
        [InlineData(true, 29, HttpStatusCode.Conflict)]
        [InlineData(true, 30, HttpStatusCode.Created)]
        [InlineData(false, 29, HttpStatusCode.Conflict)]
        [InlineData(false, 30, HttpStatusCode.Created)]
        public async Task PostSchedule_AdjacentFlight_RequiresThirtyMinuteTurnaround(
            bool beforeExistingFlight, int gapMinutes, HttpStatusCode expected)
        {
            var schedule = await SeedScheduleAsync();
            var departure = beforeExistingFlight
                ? schedule.DepartureUtc.AddMinutes(-gapMinutes).AddHours(-1)
                : schedule.ArrivalUtc.AddMinutes(gapMinutes);
            var assignment = new CreateScheduleCommand(schedule.FlightId, schedule.AircraftId, departure, departure.AddHours(1));
            using var client = CreateClient();

            using var response = await client.PostAsJsonAsync(Schedules, assignment);

            Assert.Equal(expected, response.StatusCode);
            if (expected == HttpStatusCode.Conflict)
            {
                await ApiResponseAssertions.AssertConflictAsync(response, ScheduleErrors.AircraftScheduleConflict);
            }
        }

        [Fact]
        public async Task PutSchedule_ConflictingAssignment_AllowsEditAfterCancellation()
        {
            var blocking = await SeedScheduleAsync();
            var departure = blocking.ArrivalUtc.AddMinutes(30);
            var assignment = new CreateScheduleCommand(blocking.FlightId, blocking.AircraftId, departure, departure.AddHours(1));
            using var client = CreateClient();
            using var created = await client.PostAsJsonAsync(Schedules, assignment);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var id = await created.Content.ReadFromJsonAsync<Guid>();
            var edit = new UpdateScheduleRequest(blocking.AircraftId, departure.AddMinutes(-1), assignment.Arrival);
            var path = $"{Schedules}/{id}";

            using var rejected = await client.PutAsJsonAsync(path, edit);
            await ApiResponseAssertions.AssertConflictAsync(rejected, ScheduleErrors.AircraftScheduleConflict);

            blocking.Cancel();
            await Db.SaveChangesAsync();

            using var accepted = await client.PutAsJsonAsync(path, edit);
            Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        }
    }
}
