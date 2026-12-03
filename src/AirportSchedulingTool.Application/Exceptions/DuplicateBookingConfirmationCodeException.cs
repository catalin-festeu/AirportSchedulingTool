namespace AirportSchedulingTool.Application.Exceptions
{
    public class DuplicateBookingConfirmationCodeException(Exception innerException)
        : Exception("The booking confirmation code is already in use.", innerException)
    {
    }
}
