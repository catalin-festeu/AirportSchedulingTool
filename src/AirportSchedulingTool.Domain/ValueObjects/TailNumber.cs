using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace AirportSchedulingTool.Domain.ValueObjects
{
    public sealed partial record TailNumber
    {
        public string Value { get; }
        private TailNumber(string value) => Value = value;

        public static bool TryCreate(
            string? input,
            [NotNullWhen(true)] out TailNumber? tailNumber)
        {
            var candidate = input?.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(candidate) || !TailNumberPattern().IsMatch(candidate))
            {
                tailNumber = null;
                return false;
            }

            tailNumber = new TailNumber(candidate);
            return true;
        }

        [GeneratedRegex(Constants.TailNumberRegex)]
        private static partial Regex TailNumberPattern();
    }
}
