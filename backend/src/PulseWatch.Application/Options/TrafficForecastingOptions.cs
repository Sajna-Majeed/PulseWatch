namespace PulseWatch.Application.Options;

public sealed class TrafficForecastingOptions
{
    public const string SectionName = "TrafficForecasting";

    public bool Enabled { get; set; } = true;
    public int Horizon { get; set; } = 30;
    public int WindowSize { get; set; } = 15;
    public int SeriesLength { get; set; } = 60;
    public int TrainSize { get; set; } = 120;
    public float ConfidenceLevel { get; set; } = 0.95f;
    public bool EnableConfidenceBounds { get; set; } = true;
    public int TestHoldoutMinutes { get; set; } = 30;
    public int MinimumObservations { get; set; } = 150;
    public int LookbackMinutes { get; set; } = 360;
    public int BaselineWindow { get; set; } = 30;
}
