-- Add model version to anomaly events for PROMPT 04.
-- Safe to re-run.

USE [PulseWatch];
GO

IF COL_LENGTH(N'dbo.AnomalyEvent', N'ModelVersion') IS NULL
BEGIN
    ALTER TABLE dbo.AnomalyEvent
        ADD ModelVersion INT NULL;
END
GO
