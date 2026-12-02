namespace AirportSchedulingTool.Application.Abstractions
{
    public interface ITransactionManager
    {
        Task<ITransaction> BeginSerializableAsync(CancellationToken cancellationToken);

        bool IsSerializationFailure(Exception exception);
    }

    public interface ITransaction : IAsyncDisposable
    {
        Task CommitAsync(CancellationToken cancellationToken);
    }
}
