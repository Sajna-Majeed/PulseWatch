namespace PulseWatch.Application.Contracts.Metrics;

public sealed class MetricQuery
{
    public Guid? EndpointId { get; init; }
    public DateTime? FromUtc { get; init; }
    public DateTime? ToUtc { get; init; }
}
