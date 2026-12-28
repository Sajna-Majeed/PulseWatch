namespace PulseWatch.Application.Contracts.Anomalies;

public sealed class AnomalyListQuery
{
    public Guid? EndpointId { get; init; }
    public string? Metric { get; init; }
    public string? Severity { get; init; }
    public DateTime? FromUtc { get; init; }
    public DateTime? ToUtc { get; init; }
    public int Take { get; init; } = 50;
}
