namespace AirportSchedulingTool.Domain
{
    public static class Constants
    {
        public const string AirlineIataCodeRegex = @"^(?:[A-Z]{2}|[A-Z][0-9]|[0-9][A-Z])$";
        public const string AirportIataCodeRegex = @"^[A-Z]{3}$";
        public const string AircraftIataCodeRegex = @"^[A-Z0-9]{3}$";
        public const string TailNumberRegex = @"^[A-Z0-9]+(?:-[A-Z0-9]+)?$";
        public const string FlightNumberDigitsRegex = @"^[0-9]{3}$";
    }
}
