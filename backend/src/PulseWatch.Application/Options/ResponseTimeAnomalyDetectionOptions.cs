namespace PulseWatch.Application.Options;

public sealed class ResponseTimeAnomalyDetectionOptions
{
    public const string SectionName = "ResponseTimeAnomalyDetection";

    public bool Enabled { get; set; } = true;
    public double Confidence { get; set; } = 95.0;
    public int PValueHistoryLength { get; set; } = 30;
    public int TrainingWindowSize { get; set; } = 60;
    public int SeasonalityWindowSize { get; set; } = 15;
    public string Side { get; set; } = "Positive";
    public int MinimumObservations { get; set; } = 90;
    public int LookbackMinutes { get; set; } = 360;
    public double HighSeverityPValue { get; set; } = 0.01;
    public double MediumSeverityPValue { get; set; } = 0.05;
    public double BaselineZScoreThreshold { get; set; } = 3.0;
}
