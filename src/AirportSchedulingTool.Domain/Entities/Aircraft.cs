using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.Domain.Entities
{
    public class Aircraft
    {
        public Guid Id { get; private set; }
        public string Model { get; private set; } = string.Empty;
        public IataAircraftCode AircraftCode { get; private set; } = default!;
        public TailNumber TailNumber { get; private set; } = default!;
        public Guid AirlineCodeId { get; private set;  }
        public int SeatCapacity { get; private set; }

        public Aircraft(
            string model,
            IataAircraftCode aircraftCode,
            Guid airlineCodeId,
            TailNumber tailNumber,
            int seatCapacity)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(model);
            ArgumentNullException.ThrowIfNull(aircraftCode);
            ArgumentNullException.ThrowIfNull(tailNumber);

            if (airlineCodeId == Guid.Empty)
            {
                throw new ArgumentException("Aircraft must be assigned to a valid airline");
            }

            ArgumentOutOfRangeException.ThrowIfLessThan(seatCapacity, 1);

            Id = Guid.CreateVersion7();
            Model = model;
            AircraftCode = aircraftCode;
            TailNumber = tailNumber;
            AirlineCodeId = airlineCodeId;
            SeatCapacity = seatCapacity;
        } 
    }
}
