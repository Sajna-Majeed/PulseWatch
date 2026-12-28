-- Add range indexes used by dashboard aggregation and anomaly counts.
-- Safe to re-run.

USE [PulseWatch];
GO

IF OBJECT_ID(N'dbo.MetricBucket', N'U') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1
       FROM sys.indexes
       WHERE name = N'IX_MetricBucket_BucketTime'
         AND object_id = OBJECT_ID(N'dbo.MetricBucket')
   )
BEGIN
    CREATE INDEX IX_MetricBucket_BucketTime
        ON dbo.MetricBucket (BucketTime)
        INCLUDE (EndpointId, RequestCount, ErrorCount, AvgResponseMs);
END
GO

IF OBJECT_ID(N'dbo.AnomalyEvent', N'U') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1
       FROM sys.indexes
       WHERE name = N'IX_AnomalyEvent_DetectedAt'
         AND object_id = OBJECT_ID(N'dbo.AnomalyEvent')
   )
BEGIN
    CREATE INDEX IX_AnomalyEvent_DetectedAt
        ON dbo.AnomalyEvent (DetectedAt)
        INCLUDE (EndpointId);
END
GO
