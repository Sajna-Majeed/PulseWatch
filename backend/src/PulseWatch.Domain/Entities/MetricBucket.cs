namespace PulseWatch.Domain.Entities;

public sealed class MetricBucket
{
    public long Id { get; set; }
    public Guid EndpointId { get; set; }
    public DateTime BucketStartUtc { get; set; }
    public int RequestCount { get; set; }
    public int SuccessfulRequestCount { get; set; }
    public int FailedRequestCount { get; set; }
    public decimal AverageResponseTimeMs { get; set; }
    public decimal MaxResponseTimeMs { get; set; }
    public decimal P95ResponseTimeMs { get; set; }
    public int Http5xxCount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
