namespace PulseWatch.Domain.Entities;

public sealed class MetricAggregate
{
    public long TotalRequests { get; set; }
    public double AverageResponseMs { get; set; }
    public double ErrorPercentage { get; set; }
}
