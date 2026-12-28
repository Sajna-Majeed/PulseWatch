namespace PulseWatch.Application.Abstractions;

public interface ITelemetryCollectionService
{
    Task<int> CollectAsync(DateTime utcNow, CancellationToken cancellationToken = default);
}
