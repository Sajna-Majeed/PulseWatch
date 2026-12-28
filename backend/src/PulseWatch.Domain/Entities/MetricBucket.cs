namespace PulseWatch.Domain.Entities;

public sealed class MetricBucket
{
    public long Id { get; set; }
    public Guid EndpointId { get; set; }
    public DateTime BucketTime { get; set; }
    public int RequestCount { get; set; }
    public int SuccessCount { get; set; }
    public int ErrorCount { get; set; }
    public decimal AvgResponseMs { get; set; }
    public decimal MaxResponseMs { get; set; }
    public decimal P95ResponseMs { get; set; }
    public int Http5xxCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
