using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.Exceptions;
using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.UnitTests.Domain.UnitTests
{
    public class BookingTests
    {
        [Theory]
        [InlineData(-1, "AAAA")]
        [InlineData(0, "AAAA")]
        public void Constructor_NonPositiveQuantity_ThrowsArgumentOutOfRangeException(int quantity, string confirmationCode)
        {
            // Arrange
            var scheduleId = Guid.NewGuid();

            // Act
            Action act = () => new Booking(scheduleId, quantity, confirmationCode);

            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(act);
        }

        [Fact]
        public void Cancel_ActiveBooking_SetsStatusToCanceled()
        {
            // Arrange
            var booking = CreateActiveBooking();

            // Act
            booking.Cancel();

            // Assert
            Assert.Equal(BookingStatus.Canceled, booking.BookingStatus);
        }

        [Fact]
        public void Cancel_CanceledBooking_ThrowsDomainException()
        {
            // Arrange
            var booking = CreateActiveBooking();
            booking.Cancel();

            // Act
            Action act = () => booking.Cancel();

            // Assert
            Assert.Throws<DomainException>(act);
        }

        private Booking CreateActiveBooking() =>
            new Booking(
                flightScheduleId: Guid.CreateVersion7(),
                quantity: 1,
                confirmationCode: "8D3A1F70BC492E5");
        
    }
}
