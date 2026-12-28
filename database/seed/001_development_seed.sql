-- Development seed data for PulseWatch.
-- Safe to re-run: inserts only when the named endpoint does not already exist.
-- Timestamps are UTC.

USE [PulseWatch];
GO

DECLARE @PaymentsId UNIQUEIDENTIFIER = '11111111-1111-1111-1111-111111111111';
DECLARE @OrdersId UNIQUEIDENTIFIER = '22222222-2222-2222-2222-222222222222';
DECLARE @InventoryId UNIQUEIDENTIFIER = '33333333-3333-3333-3333-333333333333';
DECLARE @Now DATETIME2(0) = DATEADD(MINUTE, DATEDIFF(MINUTE, 0, SYSUTCDATETIME()), 0);

IF NOT EXISTS (SELECT 1 FROM dbo.MonitoredEndpoint WHERE Id = @PaymentsId)
BEGIN
    INSERT INTO dbo.MonitoredEndpoint (Id, Name, BaseUrl, HttpMethod, Description, IsActive, CreatedAt, UpdatedAt)
    VALUES
        (@PaymentsId, N'Payments API', N'https://api.example.local/payments', 'GET', N'Simulated payments endpoint for local development.', 1, SYSUTCDATETIME(), SYSUTCDATETIME()),
        (@OrdersId, N'Orders API', N'https://api.example.local/orders', 'GET', N'Simulated orders endpoint for local development.', 1, SYSUTCDATETIME(), SYSUTCDATETIME()),
        (@InventoryId, N'Inventory API', N'https://api.example.local/inventory', 'POST', N'Simulated inventory endpoint for local development.', 1, SYSUTCDATETIME(), SYSUTCDATETIME());
END
GO

DECLARE @PaymentsId UNIQUEIDENTIFIER = '11111111-1111-1111-1111-111111111111';
DECLARE @Now DATETIME2(0) = DATEADD(MINUTE, DATEDIFF(MINUTE, 0, SYSUTCDATETIME()), 0);
DECLARE @Offset INT = 9;

WHILE @Offset >= 0
BEGIN
    DECLARE @BucketTime DATETIME2(0) = DATEADD(MINUTE, -@Offset, @Now);

    IF NOT EXISTS (
        SELECT 1
        FROM dbo.MetricBucket
        WHERE EndpointId = @PaymentsId
          AND BucketTime = @BucketTime
    )
    BEGIN
        INSERT INTO dbo.MetricBucket
        (
            EndpointId, BucketTime, RequestCount, SuccessCount, ErrorCount,
            AvgResponseMs, MaxResponseMs, P95ResponseMs, Http5xxCount, CreatedAt
        )
        VALUES
        (
            @PaymentsId,
            @BucketTime,
            40 + @Offset,
            39 + @Offset,
            1,
            120.500,
            240.000,
            180.250,
            1,
            SYSUTCDATETIME()
        );
    END

    SET @Offset -= 1;
END
GO
