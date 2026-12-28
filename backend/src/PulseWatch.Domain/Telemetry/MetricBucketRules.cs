using PulseWatch.Domain.Entities;

namespace PulseWatch.Domain.Telemetry;

public static class MetricBucketRules
{
    public static DateTime TruncateToMinute(DateTime timestampUtc)
    {
        var utc = timestampUtc.Kind == DateTimeKind.Utc
            ? timestampUtc
            : DateTime.SpecifyKind(timestampUtc, DateTimeKind.Utc);

        return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, 0, DateTimeKind.Utc);
    }

    public static IReadOnlyList<string> Validate(MetricBucket bucket)
    {
        var errors = new List<string>();

        if (bucket.EndpointId == Guid.Empty)
        {
            errors.Add("Endpoint ID is required.");
        }

        if (bucket.BucketTime != TruncateToMinute(bucket.BucketTime))
        {
            errors.Add("Bucket time must fall on a UTC minute boundary.");
        }

        if (bucket.RequestCount < 0 || bucket.SuccessCount < 0 || bucket.ErrorCount < 0 || bucket.Http5xxCount < 0)
        {
            errors.Add("Metric counts cannot be negative.");
        }

        if (bucket.ErrorCount > bucket.RequestCount)
        {
            errors.Add("Error count cannot exceed total requests.");
        }

        if (bucket.SuccessCount + bucket.ErrorCount != bucket.RequestCount)
        {
            errors.Add("Success count plus error count must equal total requests.");
        }

        if (bucket.Http5xxCount > bucket.ErrorCount)
        {
            errors.Add("HTTP 5xx count cannot exceed error count.");
        }

        if (bucket.AvgResponseMs < 0 || bucket.MaxResponseMs < 0 || bucket.P95ResponseMs < 0)
        {
            errors.Add("Response times cannot be negative.");
        }

        if (bucket.MaxResponseMs < bucket.AvgResponseMs)
        {
            errors.Add("Maximum response time cannot be less than the average.");
        }

        if (bucket.P95ResponseMs > bucket.MaxResponseMs)
        {
            errors.Add("P95 response time cannot exceed the maximum.");
        }

        return errors;
    }

    public static void EnsureValid(MetricBucket bucket)
    {
        var errors = Validate(bucket);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(" ", errors));
        }
    }
}
