using AirportSchedulingTool.Domain.Entities;

namespace AirportSchedulingTool.Application.Abstractions
{
    public interface IFlightRepository
    {
        void Add(Flight flight);
    }
}
