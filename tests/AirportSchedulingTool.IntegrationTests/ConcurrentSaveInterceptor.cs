using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AirportSchedulingTool.IntegrationTests
{
    internal sealed class ConcurrentSaveInterceptor : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource _bothReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _writers;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _writers) == 2)
            {
                _bothReady.SetResult();
            }

            await _bothReady.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            return result;
        }
    }
}
