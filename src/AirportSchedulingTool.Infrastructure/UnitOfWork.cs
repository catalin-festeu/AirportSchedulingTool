using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Exceptions;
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
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_Airlines_Code" })
            {
                throw new DuplicateAirlineCodeException(exception);
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_Aircraft_TailNumber" })
            {
                throw new DuplicateAircraftTailNumberException(exception);
            }
        }
    }
}
