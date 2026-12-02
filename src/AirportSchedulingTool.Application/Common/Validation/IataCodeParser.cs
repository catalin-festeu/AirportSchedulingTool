using AirportSchedulingTool.Domain.ValueObjects;
using FluentValidation;
using FluentValidation.Results;

namespace AirportSchedulingTool.Application.Common.Validation
{
    public static class IataCodeParser
    {
        public static IataAirportCode ParseAirportCode(string? input, string propertyName)
        {
            if (IataAirportCode.TryCreate(input, out var code))
            {
                return code;
            }

            throw new ValidationException([new ValidationFailure(propertyName, "Enter a valid IATA airport code.")]);
        }

        public static IataAirlineCode ParseAirlineCode(string? input, string propertyName)
        {
            if (IataAirlineCode.TryCreate(input, out var code))
            {
                return code;
            }

            throw new ValidationException([new ValidationFailure(propertyName, "Enter a valid IATA airline code.")]);
        }

        public static IataAircraftCode ParseAircraftCode(string? input, string propertyName)
        {
            if (IataAircraftCode.TryCreate(input, out var code))
            {
                return code;
            }

            throw new ValidationException([new ValidationFailure(propertyName, "Enter a valid IATA aircraft code.")]);
        }
    }
}
