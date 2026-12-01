using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace AirportSchedulingTool.Domain.ValueObjects
{
    public sealed partial record FlightNumber
    {
        public string Value { get; }
        private FlightNumber(string value) => Value = value;

        public static bool TryCreate(
            IataAirlineCode? airlineCode,
            string? digits,
            [NotNullWhen(true)] out FlightNumber? flightNumber)
        {
            var candidate = digits?.Trim();
            if (airlineCode is null || candidate is null || !FlightNumberDigitsPattern().IsMatch(candidate))
            {
                flightNumber = null;
                return false;
            }

            flightNumber = new FlightNumber(airlineCode.Value + candidate);
            return true;
        }

        [GeneratedRegex(Constants.FlightNumberDigitsRegex)]
        private static partial Regex FlightNumberDigitsPattern();
    }
}
