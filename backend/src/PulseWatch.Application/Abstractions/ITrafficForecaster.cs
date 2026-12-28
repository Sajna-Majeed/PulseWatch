using PulseWatch.Application.Contracts.Forecasts;
using PulseWatch.Application.Options;

namespace PulseWatch.Application.Abstractions;

public interface ITrafficForecaster
{
    TrafficForecastModelOutput TrainAndForecast(
        IReadOnlyList<TrafficPoint> chronologicalPoints,
        TrafficForecastingOptions options,
        int horizon);
}
