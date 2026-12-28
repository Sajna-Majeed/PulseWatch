using Microsoft.Extensions.Options;
using PulseWatch.Application.Options;
using PulseWatch.Application.Services;
using PulseWatch.Domain.Entities;
using PulseWatch.Domain.Telemetry;

namespace PulseWatch.UnitTests;

public sealed class TelemetrySimulatorTests
{
    [Fact]
    public void Generate_WithSameSeedEndpointAndMinute_IsDeterministic()
    {
        var simulator = CreateSimulator(cycleScenarios: false, scenario: TelemetryScenarios.Normal);
        var endpointId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var bucketTime = new DateTime(2026, 12, 28, 8, 15, 42, DateTimeKind.Utc);

        var first = simulator.Generate(endpointId, bucketTime);
        var second = simulator.Generate(endpointId, bucketTime);

        Assert.Equal(first.RequestCount, second.RequestCount);
        Assert.Equal(first.SuccessCount, second.SuccessCount);
        Assert.Equal(first.ErrorCount, second.ErrorCount);
        Assert.Equal(first.AverageResponseTimeMs, second.AverageResponseTimeMs);
        Assert.Equal(first.MaximumResponseTimeMs, second.MaximumResponseTimeMs);
        Assert.Equal(first.P95ResponseTimeMs, second.P95ResponseTimeMs);
        Assert.Equal(first.Http5xxCount, second.Http5xxCount);
        Assert.Equal(new DateTime(2026, 12, 28, 8, 15, 0, DateTimeKind.Utc), first.TimestampUtc);
    }

    [Theory]
    [InlineData(TelemetryScenarios.Normal)]
    [InlineData(TelemetryScenarios.TrafficSpike)]
    [InlineData(TelemetryScenarios.ResponseTimeSpike)]
    [InlineData(TelemetryScenarios.IncreasedErrorRate)]
    [InlineData(TelemetryScenarios.GradualDegradation)]
    [InlineData(TelemetryScenarios.LowTraffic)]
    public void Generate_AlwaysSatisfiesDataQualityRules(string scenario)
    {
        var simulator = CreateSimulator(cycleScenarios: false, scenario: scenario);
        var observation = simulator.Generate(Guid.NewGuid(), DateTime.UtcNow);
        var bucket = new MetricBucket
        {
            EndpointId = observation.EndpointId,
            BucketTime = observation.TimestampUtc,
            RequestCount = observation.RequestCount,
            SuccessCount = observation.SuccessCount,
            ErrorCount = observation.ErrorCount,
            AvgResponseMs = observation.AverageResponseTimeMs,
            MaxResponseMs = observation.MaximumResponseTimeMs,
            P95ResponseMs = observation.P95ResponseTimeMs,
            Http5xxCount = observation.Http5xxCount
        };

        Assert.Empty(MetricBucketRules.Validate(bucket));
        Assert.True(observation.RequestCount >= 0);
        Assert.True(observation.ErrorCount <= observation.RequestCount);
        Assert.Equal(observation.RequestCount, observation.SuccessCount + observation.ErrorCount);
    }

    [Fact]
    public void Generate_TrafficSpikeProducesMoreRequestsThanLowTraffic()
    {
        var endpointId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var bucketTime = new DateTime(2026, 12, 28, 9, 0, 0, DateTimeKind.Utc);
        var spike = CreateSimulator(false, TelemetryScenarios.TrafficSpike).Generate(endpointId, bucketTime);
        var low = CreateSimulator(false, TelemetryScenarios.LowTraffic).Generate(endpointId, bucketTime);

        Assert.True(spike.RequestCount > low.RequestCount);
    }

    [Fact]
    public void ResolveScenario_WhenCycling_RotatesThroughConfiguredScenarios()
    {
        var simulator = CreateSimulator(cycleScenarios: true, scenario: TelemetryScenarios.Normal);
        var start = DateTime.UnixEpoch.AddMinutes(15);
        var scenarios = Enumerable.Range(0, 6)
            .Select(index => simulator.ResolveScenario(start.AddMinutes(index * 15)))
            .Distinct()
            .ToList();

        Assert.Equal(6, scenarios.Count);
    }

    private static TelemetrySimulator CreateSimulator(bool cycleScenarios, string scenario) =>
        new(Options.Create(new TelemetrySimulationOptions
        {
            RandomSeed = 42,
            CycleScenarios = cycleScenarios,
            Scenario = scenario,
            ScenarioDurationMinutes = 15
        }));
}
