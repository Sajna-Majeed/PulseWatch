using PulseWatch.Application.Contracts.Forecasts;

namespace PulseWatch.Application.Abstractions;

public interface ITrafficForecastService
{
    Task<TrafficForecastRunDto> TrainAndForecastAsync(Guid endpointId, CancellationToken cancellationToken = default);
    Task<TrafficForecastRunDto> TrainQueuedAsync(Guid modelRunId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ForecastPointDto>> GetLatestForecastsAsync(Guid endpointId, CancellationToken cancellationToken = default);
    Task<ForecastEvaluationDto> GetLatestEvaluationAsync(Guid endpointId, CancellationToken cancellationToken = default);
}
