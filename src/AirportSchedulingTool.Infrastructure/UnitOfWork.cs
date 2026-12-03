using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Exceptions;
using AirportSchedulingTool.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AirportSchedulingTool.Infrastructure
{
    public class UnitOfWork(AirportDbContext dbContext) : IUnitOfWork
    {
        public async Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException exception) when 
                (exception.Entries.Any(entry => entry.Entity is FlightSchedule))
            {
                throw new ScheduleConcurrencyException(exception);
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation,
                    ConstraintName: "FK_Bookings_FlightSchedules_FlightScheduleId"
                }
                && exception.Entries.Any(entry => entry.Entity is FlightSchedule && entry.State == EntityState.Deleted))
            {
                throw new ScheduleHasBookingsException(exception);
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.ForeignKeyViolation,
                    ConstraintName: "FK_Bookings_FlightSchedules_FlightScheduleId"
                }
                && exception.Entries.Any(entry => entry.Entity is Booking && entry.State == EntityState.Added))
            {
                throw new ScheduleConcurrencyException(exception);
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation, 
                    ConstraintName: "IX_Bookings_ConfirmationCode" 
                })
            {
                throw new DuplicateBookingConfirmationCodeException(exception);
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: "IX_Airlines_Code" 
                })
            {
                throw new DuplicateAirlineCodeException(exception);
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is PostgresException
                { 
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: "IX_Aircraft_TailNumber" 
                })
            {
                throw new DuplicateAircraftTailNumberException(exception);
            }
        }
    }
}
