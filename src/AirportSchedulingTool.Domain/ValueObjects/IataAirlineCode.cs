using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace AirportSchedulingTool.Domain.ValueObjects
{
    public sealed partial record IataAirlineCode
    {
        public string Value { get; }
        private IataAirlineCode(string value) => Value = value;
        
        public static bool TryCreate(
            string? input,
            [NotNullWhen(true)] out IataAirlineCode? code)
        {
            var candidate = input?.Trim();
            if (string.IsNullOrWhiteSpace(candidate) || !AirlineCodePattern().IsMatch(candidate))
            {
                code = null;
                return false;
            }
            code = new IataAirlineCode(candidate);
            return true;
        }

        [GeneratedRegex(Constants.AirlineIataCodeRegex)]
        private static partial Regex AirlineCodePattern();
    }
}
