-- PulseWatch database creation
-- Target: SQL Server
-- Safe to re-run.

IF DB_ID(N'PulseWatch') IS NULL
BEGIN
    CREATE DATABASE [PulseWatch];
END
GO
