namespace PulseWatch.Application.Options;

public sealed class TelemetrySimulationOptions
{
    public const string SectionName = "TelemetrySimulation";

    public bool Enabled { get; set; } = true;
    public int RandomSeed { get; set; } = 20261228;
    public int IntervalSeconds { get; set; } = 60;
    public int MaxCatchUpMinutes { get; set; } = 180;
    public string Scenario { get; set; } = TelemetryScenarios.Normal;
    public bool CycleScenarios { get; set; } = true;
    public int ScenarioDurationMinutes { get; set; } = 15;
    public int BaselineRequestCount { get; set; } = 40;
    public decimal BaselineResponseMs { get; set; } = 120;
    public decimal BaselineErrorRate { get; set; } = 0.02m;
}
