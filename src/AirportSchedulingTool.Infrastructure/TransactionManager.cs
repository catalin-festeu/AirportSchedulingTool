using System.Data;
using AirportSchedulingTool.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace AirportSchedulingTool.Infrastructure
{
    public class TransactionManager(AirportDbContext dbContext) : ITransactionManager
    {
        public async Task<ITransaction> BeginSerializableAsync(CancellationToken cancellationToken)
        {
            var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            return new EfTransaction(transaction);
        }

        public bool IsSerializationFailure(Exception exception) =>
            exception.GetBaseException() is PostgresException 
            {
                 SqlState: PostgresErrorCodes.SerializationFailure 
            };

        private class EfTransaction(IDbContextTransaction transaction) : ITransaction
        {
            public Task CommitAsync(CancellationToken cancellationToken) =>
                transaction.CommitAsync(cancellationToken);

            public ValueTask DisposeAsync() => transaction.DisposeAsync();
        }
    }
}
