using Microsoft.Extensions.Options;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Contracts.Telemetry;
using PulseWatch.Application.Options;
using PulseWatch.Domain.Telemetry;

namespace PulseWatch.Application.Services;

public sealed class TelemetrySimulator : ITelemetrySimulator
{
    private readonly TelemetrySimulationOptions _options;

    public TelemetrySimulator(IOptions<TelemetrySimulationOptions> options)
    {
        _options = options.Value;
    }

    public string ResolveScenario(DateTime bucketTimeUtc)
    {
        if (!_options.CycleScenarios)
        {
            return TelemetryScenarios.Normalize(_options.Scenario);
        }

        var duration = Math.Max(1, _options.ScenarioDurationMinutes);
        var minuteIndex = (int)(MetricBucketRules.TruncateToMinute(bucketTimeUtc) - DateTime.UnixEpoch).TotalMinutes;
        var scenarioIndex = Math.Abs(minuteIndex / duration) % TelemetryScenarios.All.Count;
        return TelemetryScenarios.All[scenarioIndex];
    }

    public TelemetryObservation Generate(Guid endpointId, DateTime bucketTimeUtc)
    {
        var bucketTime = MetricBucketRules.TruncateToMinute(bucketTimeUtc);
        var scenario = ResolveScenario(bucketTime);
        var random = new Random(CreateStableSeed(_options.RandomSeed, endpointId, bucketTime));
        var profile = BuildProfile(scenario, bucketTime, random);

        var requestCount = Math.Max(0, profile.RequestCount);
        var errorCount = requestCount == 0
            ? 0
            : Math.Clamp((int)Math.Round(requestCount * profile.ErrorRate), 0, requestCount);
        var successCount = requestCount - errorCount;
        var http5xxCount = errorCount == 0
            ? 0
            : Math.Clamp((int)Math.Round(errorCount * profile.Http5xxShare), 0, errorCount);

        var average = requestCount == 0 ? 0 : Math.Max(0, profile.AverageResponseMs);
        var maximum = requestCount == 0 ? 0 : Math.Max(average, profile.MaxResponseMs);
        var p95 = requestCount == 0 ? 0 : Math.Clamp(profile.P95ResponseMs, average, maximum);

        return new TelemetryObservation
        {
            EndpointId = endpointId,
            TimestampUtc = bucketTime,
            RequestCount = requestCount,
            SuccessCount = successCount,
            ErrorCount = errorCount,
            AverageResponseTimeMs = decimal.Round(average, 3),
            MaximumResponseTimeMs = decimal.Round(maximum, 3),
            P95ResponseTimeMs = decimal.Round(p95, 3),
            Http5xxCount = http5xxCount
        };
    }

    private ScenarioProfile BuildProfile(string scenario, DateTime bucketTime, Random random)
    {
        var jitter = (decimal)(random.NextDouble() * 0.16 - 0.08);
        var baselineRequests = Math.Max(0, _options.BaselineRequestCount);
        var baselineLatency = Math.Max(0, _options.BaselineResponseMs);
        var baselineErrorRate = Math.Clamp(_options.BaselineErrorRate, 0, 1);

        return scenario switch
        {
            TelemetryScenarios.TrafficSpike => CreateProfile(
                requests: ScaleCount(baselineRequests * 4.5m, jitter, random),
                average: Scale(baselineLatency * 1.15m, jitter, random),
                errorRate: baselineErrorRate,
                http5xxShare: 0.35m),
            TelemetryScenarios.ResponseTimeSpike => CreateProfile(
                requests: ScaleCount(baselineRequests, jitter, random),
                average: Scale(baselineLatency * 4.2m, jitter, random),
                errorRate: baselineErrorRate + 0.03m,
                http5xxShare: 0.45m),
            TelemetryScenarios.IncreasedErrorRate => CreateProfile(
                requests: ScaleCount(baselineRequests, jitter, random),
                average: Scale(baselineLatency * 1.25m, jitter, random),
                errorRate: 0.28m,
                http5xxShare: 0.70m),
            TelemetryScenarios.GradualDegradation => CreateDegradationProfile(bucketTime, baselineRequests, baselineLatency, baselineErrorRate, jitter, random),
            TelemetryScenarios.LowTraffic => CreateProfile(
                requests: Math.Max(0, ScaleCount(Math.Max(1, baselineRequests / 8), jitter, random)),
                average: Scale(baselineLatency * 0.9m, jitter, random),
                errorRate: baselineErrorRate,
                http5xxShare: 0.25m),
            _ => CreateProfile(
                requests: ScaleCount(baselineRequests, jitter, random),
                average: Scale(baselineLatency, jitter, random),
                errorRate: baselineErrorRate,
                http5xxShare: 0.30m)
        };
    }

    private ScenarioProfile CreateDegradationProfile(
        DateTime bucketTime,
        int baselineRequests,
        decimal baselineLatency,
        decimal baselineErrorRate,
        decimal jitter,
        Random random)
    {
        var duration = Math.Max(1, _options.ScenarioDurationMinutes);
        var minuteIndex = (int)(bucketTime - DateTime.UnixEpoch).TotalMinutes;
        var progress = (minuteIndex % duration) / (decimal)duration;
        var latencyFactor = 1.0m + (progress * 2.4m);

        return CreateProfile(
            requests: ScaleCount(baselineRequests, jitter, random),
            average: Scale(baselineLatency * latencyFactor, jitter, random),
            errorRate: baselineErrorRate + (progress * 0.08m),
            http5xxShare: 0.50m);
    }

    private static ScenarioProfile CreateProfile(int requests, decimal average, decimal errorRate, decimal http5xxShare)
    {
        var safeAverage = Math.Max(0, average);
        var max = safeAverage * 1.85m;
        var p95 = safeAverage * 1.45m;
        return new ScenarioProfile(Math.Max(0, requests), safeAverage, max, p95, Math.Clamp(errorRate, 0, 1), http5xxShare);
    }

    private static int ScaleCount(decimal value, decimal jitter, Random random)
    {
        var scaled = value * (1 + jitter) + random.Next(-2, 3);
        return Math.Max(0, (int)Math.Round(scaled));
    }

    private static decimal Scale(decimal value, decimal jitter, Random random) =>
        Math.Max(0, value * (1 + jitter) + (decimal)(random.NextDouble() * 4 - 2));

    private static int CreateStableSeed(int seed, Guid endpointId, DateTime bucketTime)
    {
        unchecked
        {
            var hash = seed;
            foreach (var value in endpointId.ToByteArray())
            {
                hash = (hash * 397) ^ value;
            }

            hash = (hash * 397) ^ bucketTime.Year;
            hash = (hash * 397) ^ bucketTime.Month;
            hash = (hash * 397) ^ bucketTime.Day;
            hash = (hash * 397) ^ bucketTime.Hour;
            hash = (hash * 397) ^ bucketTime.Minute;
            return hash;
        }
    }

    private readonly record struct ScenarioProfile(
        int RequestCount,
        decimal AverageResponseMs,
        decimal MaxResponseMs,
        decimal P95ResponseMs,
        decimal ErrorRate,
        decimal Http5xxShare);
}
