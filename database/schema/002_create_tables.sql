-- PulseWatch initial schema
-- All timestamps are UTC.
-- Safe to re-run: objects are created only when missing.

USE [PulseWatch];
GO

IF OBJECT_ID(N'dbo.MonitoredEndpoint', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MonitoredEndpoint
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_MonitoredEndpoint PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        Name NVARCHAR(200) NOT NULL,
        Url NVARCHAR(2048) NOT NULL,
        HttpMethod VARCHAR(10) NOT NULL,
        Description NVARCHAR(1000) NULL,
        IsEnabled BIT NOT NULL CONSTRAINT DF_MonitoredEndpoint_IsEnabled DEFAULT (1),
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_MonitoredEndpoint_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_MonitoredEndpoint_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_MonitoredEndpoint_Name UNIQUE (Name),
        CONSTRAINT CK_MonitoredEndpoint_HttpMethod CHECK (HttpMethod IN ('GET', 'POST', 'PUT', 'PATCH', 'DELETE', 'HEAD', 'OPTIONS'))
    );
END
GO

IF OBJECT_ID(N'dbo.MetricBucket', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MetricBucket
    (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MetricBucket PRIMARY KEY,
        EndpointId UNIQUEIDENTIFIER NOT NULL,
        BucketStartUtc DATETIME2(0) NOT NULL,
        RequestCount INT NOT NULL,
        SuccessfulRequestCount INT NOT NULL,
        FailedRequestCount INT NOT NULL,
        AverageResponseTimeMs DECIMAL(12,3) NOT NULL,
        MaxResponseTimeMs DECIMAL(12,3) NOT NULL,
        P95ResponseTimeMs DECIMAL(12,3) NOT NULL,
        Http5xxCount INT NOT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_MetricBucket_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_MetricBucket_MonitoredEndpoint FOREIGN KEY (EndpointId) REFERENCES dbo.MonitoredEndpoint (Id),
        CONSTRAINT UQ_MetricBucket_Endpoint_Bucket UNIQUE (EndpointId, BucketStartUtc),
        CONSTRAINT CK_MetricBucket_Counts CHECK (
            RequestCount >= 0
            AND SuccessfulRequestCount >= 0
            AND FailedRequestCount >= 0
            AND Http5xxCount >= 0
            AND SuccessfulRequestCount + FailedRequestCount = RequestCount
        ),
        CONSTRAINT CK_MetricBucket_ResponseTimes CHECK (
            AverageResponseTimeMs >= 0
            AND MaxResponseTimeMs >= 0
            AND P95ResponseTimeMs >= 0
        )
    );

    CREATE INDEX IX_MetricBucket_Endpoint_BucketStartUtc
        ON dbo.MetricBucket (EndpointId, BucketStartUtc DESC);
END
GO

IF OBJECT_ID(N'dbo.ModelRun', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ModelRun
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ModelRun PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        ModelType VARCHAR(50) NOT NULL,
        Version INT NOT NULL,
        Status VARCHAR(30) NOT NULL,
        TrainingStartedAtUtc DATETIME2(3) NOT NULL,
        TrainingCompletedAtUtc DATETIME2(3) NULL,
        DatasetStartUtc DATETIME2(3) NULL,
        DatasetEndUtc DATETIME2(3) NULL,
        ObservationCount INT NULL,
        EndpointId UNIQUEIDENTIFIER NULL,
        EvaluationMetricsJson NVARCHAR(MAX) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_ModelRun_IsActive DEFAULT (0),
        ArtifactFileName NVARCHAR(260) NULL,
        FailureReason NVARCHAR(2000) NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_ModelRun_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_ModelRun_MonitoredEndpoint FOREIGN KEY (EndpointId) REFERENCES dbo.MonitoredEndpoint (Id),
        CONSTRAINT UQ_ModelRun_Type_Endpoint_Version UNIQUE (ModelType, EndpointId, Version),
        CONSTRAINT CK_ModelRun_ModelType CHECK (ModelType IN ('ResponseTimeAnomaly', 'TrafficAnomaly', 'TrafficForecast')),
        CONSTRAINT CK_ModelRun_Status CHECK (Status IN ('Pending', 'Training', 'Succeeded', 'Failed')),
        CONSTRAINT CK_ModelRun_Version CHECK (Version > 0)
    );

    CREATE INDEX IX_ModelRun_Type_Active
        ON dbo.ModelRun (ModelType, IsActive)
        INCLUDE (Version, Status, TrainingCompletedAtUtc);
END
GO

IF OBJECT_ID(N'dbo.AnomalyEvent', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AnomalyEvent
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_AnomalyEvent PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        EndpointId UNIQUEIDENTIFIER NOT NULL,
        DetectedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_AnomalyEvent_DetectedAtUtc DEFAULT (SYSUTCDATETIME()),
        ObservationTimestampUtc DATETIME2(0) NOT NULL,
        MetricName VARCHAR(50) NOT NULL,
        ObservedValue FLOAT NOT NULL,
        AnomalyScore FLOAT NOT NULL,
        DetectionSource VARCHAR(30) NOT NULL,
        ModelRunId UNIQUEIDENTIFIER NULL,
        Severity VARCHAR(20) NULL,
        Description NVARCHAR(1000) NULL,
        CONSTRAINT FK_AnomalyEvent_MonitoredEndpoint FOREIGN KEY (EndpointId) REFERENCES dbo.MonitoredEndpoint (Id),
        CONSTRAINT FK_AnomalyEvent_ModelRun FOREIGN KEY (ModelRunId) REFERENCES dbo.ModelRun (Id),
        CONSTRAINT UQ_AnomalyEvent_Dedup UNIQUE (EndpointId, ObservationTimestampUtc, MetricName, DetectionSource),
        CONSTRAINT CK_AnomalyEvent_DetectionSource CHECK (DetectionSource IN ('MlModel', 'Threshold'))
    );

    CREATE INDEX IX_AnomalyEvent_Endpoint_DetectedAtUtc
        ON dbo.AnomalyEvent (EndpointId, DetectedAtUtc DESC);
END
GO

IF OBJECT_ID(N'dbo.ForecastResult', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ForecastResult
    (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ForecastResult PRIMARY KEY,
        ModelRunId UNIQUEIDENTIFIER NOT NULL,
        EndpointId UNIQUEIDENTIFIER NOT NULL,
        ForecastGeneratedAtUtc DATETIME2(3) NOT NULL,
        TargetTimestampUtc DATETIME2(0) NOT NULL,
        PredictedRequestCount FLOAT NOT NULL,
        LowerBound FLOAT NULL,
        UpperBound FLOAT NULL,
        ActualRequestCount INT NULL,
        EvaluatedAtUtc DATETIME2(3) NULL,
        CONSTRAINT FK_ForecastResult_ModelRun FOREIGN KEY (ModelRunId) REFERENCES dbo.ModelRun (Id),
        CONSTRAINT FK_ForecastResult_MonitoredEndpoint FOREIGN KEY (EndpointId) REFERENCES dbo.MonitoredEndpoint (Id),
        CONSTRAINT UQ_ForecastResult_Run_Endpoint_Target UNIQUE (ModelRunId, EndpointId, TargetTimestampUtc)
    );

    CREATE INDEX IX_ForecastResult_Endpoint_Target
        ON dbo.ForecastResult (EndpointId, TargetTimestampUtc DESC);
END
GO
