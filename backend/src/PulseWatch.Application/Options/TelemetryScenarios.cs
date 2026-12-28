namespace PulseWatch.Application.Options;

public static class TelemetryScenarios
{
    public const string Normal = "Normal";
    public const string TrafficSpike = "TrafficSpike";
    public const string ResponseTimeSpike = "ResponseTimeSpike";
    public const string IncreasedErrorRate = "IncreasedErrorRate";
    public const string GradualDegradation = "GradualDegradation";
    public const string LowTraffic = "LowTraffic";

    public static readonly IReadOnlyList<string> All =
    [
        Normal,
        TrafficSpike,
        ResponseTimeSpike,
        IncreasedErrorRate,
        GradualDegradation,
        LowTraffic
    ];

    public static bool IsSupported(string? scenario) =>
        !string.IsNullOrWhiteSpace(scenario)
        && All.Contains(scenario.Trim(), StringComparer.OrdinalIgnoreCase);

    public static string Normalize(string scenario)
    {
        var match = All.FirstOrDefault(item => item.Equals(scenario.Trim(), StringComparison.OrdinalIgnoreCase));
        return match ?? Normal;
    }
}
