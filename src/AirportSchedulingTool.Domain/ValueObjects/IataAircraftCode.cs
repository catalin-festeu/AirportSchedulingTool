using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace AirportSchedulingTool.Domain.ValueObjects
{
    public sealed partial record IataAircraftCode
    {
        public string Value { get; }
        private IataAircraftCode(string value) => Value = value;

        public static bool TryCreate(
            string? input,
            [NotNullWhen(true)] out IataAircraftCode? code)
        {
            var candidate = input?.Trim();
            if (string.IsNullOrWhiteSpace(candidate) || !AircraftCodePattern().IsMatch(candidate))
            {
                code = null;
                return false;
            }

            code = new IataAircraftCode(candidate);
            return true;
        }

        [GeneratedRegex(Constants.AircraftIataCodeRegex)]
        private static partial Regex AircraftCodePattern();
    }
}
