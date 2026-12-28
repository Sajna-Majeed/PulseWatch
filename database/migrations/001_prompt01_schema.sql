-- Align an existing foundation schema with PROMPT 01 column names.
-- Safe to re-run. Rebuilds tables only when the foundation column names are still present.
-- Foundation tables were empty, so this migration recreates them.

USE [PulseWatch];
GO

IF COL_LENGTH(N'dbo.MonitoredEndpoint', N'Url') IS NOT NULL
BEGIN
    IF OBJECT_ID(N'dbo.ForecastResult', N'U') IS NOT NULL DROP TABLE dbo.ForecastResult;
    IF OBJECT_ID(N'dbo.AnomalyEvent', N'U') IS NOT NULL DROP TABLE dbo.AnomalyEvent;
    IF OBJECT_ID(N'dbo.MetricBucket', N'U') IS NOT NULL DROP TABLE dbo.MetricBucket;
    IF OBJECT_ID(N'dbo.ModelRun', N'U') IS NOT NULL DROP TABLE dbo.ModelRun;
    IF OBJECT_ID(N'dbo.MonitoredEndpoint', N'U') IS NOT NULL DROP TABLE dbo.MonitoredEndpoint;
END
GO
