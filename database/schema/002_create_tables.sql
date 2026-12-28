-- PulseWatch initial schema
-- All DATETIME2 values are UTC.
-- Safe to re-run on a fresh database: objects are created only when missing.

USE [PulseWatch];
GO

IF OBJECT_ID(N'dbo.MonitoredEndpoint', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MonitoredEndpoint
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_MonitoredEndpoint PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        Name NVARCHAR(200) NOT NULL,
        BaseUrl NVARCHAR(2048) NOT NULL,
        HttpMethod VARCHAR(10) NOT NULL,
        Description NVARCHAR(1000) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_MonitoredEndpoint_IsActive DEFAULT (1),
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_MonitoredEndpoint_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_MonitoredEndpoint_UpdatedAt DEFAULT (SYSUTCDATETIME()),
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
        BucketTime DATETIME2(0) NOT NULL,
        RequestCount INT NOT NULL,
        SuccessCount INT NOT NULL,
        ErrorCount INT NOT NULL,
        AvgResponseMs DECIMAL(12,3) NOT NULL,
        MaxResponseMs DECIMAL(12,3) NOT NULL,
        P95ResponseMs DECIMAL(12,3) NOT NULL,
        Http5xxCount INT NOT NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_MetricBucket_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_MetricBucket_MonitoredEndpoint FOREIGN KEY (EndpointId) REFERENCES dbo.MonitoredEndpoint (Id),
        CONSTRAINT UQ_MetricBucket_Endpoint_BucketTime UNIQUE (EndpointId, BucketTime),
        CONSTRAINT CK_MetricBucket_Minute CHECK (BucketTime = DATEADD(MINUTE, DATEDIFF(MINUTE, 0, BucketTime), 0)),
        CONSTRAINT CK_MetricBucket_Counts CHECK (
            RequestCount >= 0
            AND SuccessCount >= 0
            AND ErrorCount >= 0
            AND Http5xxCount >= 0
            AND SuccessCount + ErrorCount = RequestCount
        ),
        CONSTRAINT CK_MetricBucket_ResponseTimes CHECK (
            AvgResponseMs >= 0
            AND MaxResponseMs >= 0
            AND P95ResponseMs >= 0
        )
    );

    CREATE INDEX IX_MetricBucket_Endpoint_BucketTime
        ON dbo.MetricBucket (EndpointId, BucketTime DESC);

    CREATE INDEX IX_MetricBucket_BucketTime
        ON dbo.MetricBucket (BucketTime)
        INCLUDE (EndpointId, RequestCount, ErrorCount, AvgResponseMs);
END
GO

IF OBJECT_ID(N'dbo.ModelRun', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ModelRun
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ModelRun PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        ModelType VARCHAR(50) NOT NULL,
        ModelVersion INT NOT NULL,
        ModelPath NVARCHAR(500) NULL,
        TrainingStartedAt DATETIME2(3) NOT NULL,
        TrainingCompletedAt DATETIME2(3) NULL,
        TrainingRecordCount INT NULL,
        EvaluationMetrics NVARCHAR(MAX) NULL,
        Status VARCHAR(30) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_ModelRun_IsActive DEFAULT (0),
        EndpointId UNIQUEIDENTIFIER NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_ModelRun_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_ModelRun_MonitoredEndpoint FOREIGN KEY (EndpointId) REFERENCES dbo.MonitoredEndpoint (Id),
        CONSTRAINT UQ_ModelRun_Type_Endpoint_Version UNIQUE (ModelType, EndpointId, ModelVersion),
        CONSTRAINT CK_ModelRun_ModelType CHECK (ModelType IN ('ResponseTimeAnomaly', 'TrafficAnomaly', 'TrafficForecast')),
        CONSTRAINT CK_ModelRun_Status CHECK (Status IN ('Pending', 'Training', 'Succeeded', 'Failed')),
        CONSTRAINT CK_ModelRun_ModelVersion CHECK (ModelVersion > 0)
    );

    CREATE INDEX IX_ModelRun_Type_Active
        ON dbo.ModelRun (ModelType, IsActive)
        INCLUDE (ModelVersion, Status, TrainingCompletedAt);
END
GO

IF OBJECT_ID(N'dbo.AnomalyEvent', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AnomalyEvent
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_AnomalyEvent PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        EndpointId UNIQUEIDENTIFIER NOT NULL,
        ModelRunId UNIQUEIDENTIFIER NULL,
        DetectedAt DATETIME2(3) NOT NULL CONSTRAINT DF_AnomalyEvent_DetectedAt DEFAULT (SYSUTCDATETIME()),
        ObservationTime DATETIME2(0) NOT NULL,
        MetricName VARCHAR(50) NOT NULL,
        ObservedValue FLOAT NOT NULL,
        AnomalyScore FLOAT NOT NULL,
        Severity VARCHAR(20) NULL,
        Description NVARCHAR(1000) NULL,
        Status VARCHAR(30) NOT NULL CONSTRAINT DF_AnomalyEvent_Status DEFAULT ('Open'),
        DetectionSource VARCHAR(30) NOT NULL CONSTRAINT DF_AnomalyEvent_DetectionSource DEFAULT ('MlModel'),
        ModelVersion INT NULL,
        CONSTRAINT FK_AnomalyEvent_MonitoredEndpoint FOREIGN KEY (EndpointId) REFERENCES dbo.MonitoredEndpoint (Id),
        CONSTRAINT FK_AnomalyEvent_ModelRun FOREIGN KEY (ModelRunId) REFERENCES dbo.ModelRun (Id),
        CONSTRAINT UQ_AnomalyEvent_Dedup UNIQUE (EndpointId, ObservationTime, MetricName, DetectionSource),
        CONSTRAINT CK_AnomalyEvent_Status CHECK (Status IN ('Open', 'Acknowledged', 'Resolved')),
        CONSTRAINT CK_AnomalyEvent_DetectionSource CHECK (DetectionSource IN ('MlModel', 'Threshold'))
    );

    CREATE INDEX IX_AnomalyEvent_Endpoint_DetectedAt
        ON dbo.AnomalyEvent (EndpointId, DetectedAt DESC);

    CREATE INDEX IX_AnomalyEvent_DetectedAt
        ON dbo.AnomalyEvent (DetectedAt)
        INCLUDE (EndpointId);
END
GO

IF OBJECT_ID(N'dbo.ForecastResult', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ForecastResult
    (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ForecastResult PRIMARY KEY,
        EndpointId UNIQUEIDENTIFIER NOT NULL,
        ModelRunId UNIQUEIDENTIFIER NOT NULL,
        ForecastTime DATETIME2(0) NOT NULL,
        PredictedRequestCount FLOAT NOT NULL,
        LowerBound FLOAT NULL,
        UpperBound FLOAT NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_ForecastResult_CreatedAt DEFAULT (SYSUTCDATETIME()),
        ActualRequestCount INT NULL,
        EvaluatedAt DATETIME2(3) NULL,
        CONSTRAINT FK_ForecastResult_ModelRun FOREIGN KEY (ModelRunId) REFERENCES dbo.ModelRun (Id),
        CONSTRAINT FK_ForecastResult_MonitoredEndpoint FOREIGN KEY (EndpointId) REFERENCES dbo.MonitoredEndpoint (Id),
        CONSTRAINT UQ_ForecastResult_Run_Endpoint_Time UNIQUE (ModelRunId, EndpointId, ForecastTime),
        CONSTRAINT CK_ForecastResult_Minute CHECK (ForecastTime = DATEADD(MINUTE, DATEDIFF(MINUTE, 0, ForecastTime), 0))
    );

    CREATE INDEX IX_ForecastResult_Endpoint_ForecastTime
        ON dbo.ForecastResult (EndpointId, ForecastTime DESC);
END
GO
