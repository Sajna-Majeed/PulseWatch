using PulseWatch.Domain.Entities;

namespace PulseWatch.Application.Abstractions.Persistence;

public interface IForecastResultRepository
{
    Task InsertAsync(ForecastResult forecastResult, CancellationToken cancellationToken = default);
    Task InsertManyAsync(IReadOnlyList<ForecastResult> forecastResults, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ForecastResult>> ListAsync(
        Guid endpointId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ForecastResult>> ListByModelRunAsync(
        Guid modelRunId,
        CancellationToken cancellationToken = default);
    Task UpdateActualAsync(
        long id,
        int actualRequestCount,
        DateTime evaluatedAt,
        CancellationToken cancellationToken = default);
}
