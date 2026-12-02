using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace AirportSchedulingTool.Domain.ValueObjects
{
    public sealed partial record IataAirportCode
    {
        public string Value { get; }
        private IataAirportCode(string value) => Value = value;

        public static bool TryCreate(
            string? input,
            [NotNullWhen(true)] out IataAirportCode? code)
        {
            var candidate = input?.Trim();
            if (string.IsNullOrWhiteSpace(candidate) || !AirportCodePattern().IsMatch(candidate))
            {
                code = null;
                return false;
            }

            code = new IataAirportCode(candidate);
            return true;
        }

        [GeneratedRegex(Constants.AirportIataCodeRegex)]
        private static partial Regex AirportCodePattern();
    }
}
