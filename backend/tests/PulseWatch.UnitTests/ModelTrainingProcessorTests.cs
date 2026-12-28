using Microsoft.Extensions.Logging.Abstractions;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Contracts.Anomalies;
using PulseWatch.Application.Contracts.Forecasts;
using PulseWatch.Application.Services;
using PulseWatch.Domain.Entities;
using PulseWatch.Domain.Enums;

namespace PulseWatch.UnitTests;

public sealed class ModelTrainingProcessorTests
{
    [Fact]
    public async Task ProcessNextAsync_ActivatesOnlyACompleteSucceededModel()
    {
        var endpointId = Guid.NewGuid();
        var modelRuns = new ModelManagementServiceTests.FakeModelRunRepository();
        var pending = CreatePending(endpointId, ModelTypes.TrafficForecast);
        modelRuns.Items.Add(pending);
        var artifacts = new FakeArtifactStore();
        artifacts.Saved["traffic-forecast/model.zip"] = [1, 2, 3];
        var processor = CreateProcessor(
            modelRuns,
            artifacts,
            forecast: new SuccessfulForecastService(modelRuns, artifacts, endpointId));

        Assert.True(await processor.ProcessNextAsync());

        var completed = Assert.Single(modelRuns.Items);
        Assert.Equal(ModelRunStatuses.Succeeded, completed.Status);
        Assert.True(completed.IsActive);
        Assert.Equal("traffic-forecast/model.zip", completed.ModelPath);
    }

    [Fact]
    public async Task ProcessNextAsync_FailedTrainingDoesNotReplaceTheActiveModel()
    {
        var endpointId = Guid.NewGuid();
        var modelRuns = new ModelManagementServiceTests.FakeModelRunRepository();
        var active = new ModelRun
        {
            Id = Guid.NewGuid(),
            EndpointId = endpointId,
            ModelType = ModelTypes.TrafficForecast,
            ModelVersion = 1,
            ModelPath = "traffic-forecast/v1/model.zip",
            TrainingStartedAt = DateTime.UtcNow.AddMinutes(-10),
            TrainingCompletedAt = DateTime.UtcNow.AddMinutes(-9),
            TrainingRecordCount = 120,
            Status = ModelRunStatuses.Succeeded,
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddMinutes(-10)
        };
        modelRuns.Items.Add(active);
        modelRuns.Items.Add(CreatePending(endpointId, ModelTypes.TrafficForecast, version: 2));
        var processor = CreateProcessor(modelRuns, new FakeArtifactStore(), forecast: new FailingForecastService());

        Assert.True(await processor.ProcessNextAsync());

        Assert.True(active.IsActive);
        var failed = modelRuns.Items.Single(item => item.ModelVersion == 2);
        Assert.Equal(ModelRunStatuses.Failed, failed.Status);
        Assert.False(failed.IsActive);
        Assert.Contains("training failed", failed.EvaluationMetrics);
    }

    [Fact]
    public async Task ProcessNextAsync_IncompleteSuccessIsMarkedFailedAndLeftInactive()
    {
        var endpointId = Guid.NewGuid();
        var modelRuns = new ModelManagementServiceTests.FakeModelRunRepository();
        var active = new ModelRun
        {
            Id = Guid.NewGuid(),
            EndpointId = endpointId,
            ModelType = ModelTypes.ResponseTimeAnomaly,
            ModelVersion = 1,
            ModelPath = "response-time/v1/state.zip",
            TrainingStartedAt = DateTime.UtcNow.AddMinutes(-10),
            TrainingCompletedAt = DateTime.UtcNow.AddMinutes(-9),
            TrainingRecordCount = 90,
            Status = ModelRunStatuses.Succeeded,
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddMinutes(-10)
        };
        modelRuns.Items.Add(active);
        modelRuns.Items.Add(CreatePending(endpointId, ModelTypes.ResponseTimeAnomaly, version: 2));
        var processor = CreateProcessor(
            modelRuns,
            new FakeArtifactStore(),
            anomaly: new IncompleteAnomalyService(modelRuns));

        Assert.True(await processor.ProcessNextAsync());

        Assert.True(active.IsActive);
        var incomplete = modelRuns.Items.Single(item => item.ModelVersion == 2);
        Assert.Equal(ModelRunStatuses.Failed, incomplete.Status);
        Assert.False(incomplete.IsActive);
    }

    private static ModelTrainingProcessor CreateProcessor(
        ModelManagementServiceTests.FakeModelRunRepository modelRuns,
        FakeArtifactStore artifacts,
        IAnomalyDetectionService? anomaly = null,
        ITrafficForecastService? forecast = null) =>
        new(
            modelRuns,
            anomaly ?? new UnusedAnomalyService(),
            forecast ?? new UnusedForecastService(),
            artifacts,
            NullLogger<ModelTrainingProcessor>.Instance);

    private static ModelRun CreatePending(Guid endpointId, string modelType, int version = 1) => new()
    {
        Id = Guid.NewGuid(),
        EndpointId = endpointId,
        ModelType = modelType,
        ModelVersion = version,
        TrainingStartedAt = DateTime.UtcNow,
        Status = ModelRunStatuses.Pending,
        IsActive = false,
        CreatedAt = DateTime.UtcNow
    };

    private sealed class SuccessfulForecastService(
        ModelManagementServiceTests.FakeModelRunRepository modelRuns,
        FakeArtifactStore artifacts,
        Guid endpointId) : UnusedForecastService
    {
        public override async Task<TrafficForecastRunDto> TrainQueuedAsync(Guid modelRunId, CancellationToken cancellationToken = default)
        {
            var run = await modelRuns.GetByIdAsync(modelRunId, cancellationToken) ?? throw new InvalidOperationException();
            run.ModelPath = "traffic-forecast/model.zip";
            run.TrainingCompletedAt = DateTime.UtcNow;
            run.TrainingRecordCount = 120;
            run.Status = ModelRunStatuses.Succeeded;
            run.IsActive = true;
            artifacts.Saved[run.ModelPath] = [1, 2, 3];
            return new TrafficForecastRunDto
            {
                ModelRunId = run.Id,
                EndpointId = endpointId,
                ModelType = run.ModelType,
                ModelVersion = run.ModelVersion,
                Status = run.Status,
                TrainingRecordCount = 120,
                Horizon = 30,
                TrainingStartedAt = run.TrainingStartedAt,
                TrainingCompletedAt = run.TrainingCompletedAt,
                Forecasts = []
            };
        }
    }

    private sealed class FailingForecastService : UnusedForecastService
    {
        public override Task<TrafficForecastRunDto> TrainQueuedAsync(Guid modelRunId, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("training failed");
    }

    private sealed class IncompleteAnomalyService(ModelManagementServiceTests.FakeModelRunRepository modelRuns) : UnusedAnomalyService
    {
        public override async Task<AnomalyDetectionRunDto> RetrainQueuedAsync(Guid modelRunId, CancellationToken cancellationToken = default)
        {
            var run = await modelRuns.GetByIdAsync(modelRunId, cancellationToken) ?? throw new InvalidOperationException();
            run.Status = ModelRunStatuses.Succeeded;
            run.IsActive = true;
            run.TrainingCompletedAt = DateTime.UtcNow;
            run.TrainingRecordCount = 90;
            run.ModelPath = null;
            return new AnomalyDetectionRunDto
            {
                ModelRunId = run.Id,
                EndpointId = run.EndpointId ?? Guid.Empty,
                ModelType = run.ModelType,
                ModelVersion = run.ModelVersion,
                Status = run.Status,
                TrainingRecordCount = 90,
                ObservationCount = 90,
                AnomalyCount = 0,
                TrainingStartedAt = run.TrainingStartedAt,
                TrainingCompletedAt = run.TrainingCompletedAt
            };
        }
    }

    private class UnusedForecastService : ITrafficForecastService
    {
        public virtual Task<TrafficForecastRunDto> TrainAndForecastAsync(Guid endpointId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public virtual Task<TrafficForecastRunDto> TrainQueuedAsync(Guid modelRunId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<ForecastPointDto>> GetLatestForecastsAsync(Guid endpointId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ForecastEvaluationDto> GetLatestEvaluationAsync(Guid endpointId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private class UnusedAnomalyService : IAnomalyDetectionService
    {
        public Task<AnomalyDetectionRunDto> DetectResponseTimeAsync(Guid endpointId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public virtual Task<AnomalyDetectionRunDto> RetrainQueuedAsync(Guid modelRunId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<AnomalyEventDto>> ListRecentAsync(Guid? endpointId, int take, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<AnomalyEventDto>> ListAsync(AnomalyListQuery query, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakeArtifactStore : IModelArtifactStore
    {
        public Dictionary<string, byte[]> Saved { get; } = new(StringComparer.OrdinalIgnoreCase);

        public string GetModelPath(Guid endpointId, int modelVersion) => "unused";
        public string GetStatePath(Guid endpointId, int modelVersion) => "unused";
        public string GetForecastModelPath(Guid endpointId, int modelVersion) => "unused";

        public Task SaveAsync(string relativePath, byte[] content, CancellationToken cancellationToken = default)
        {
            Saved[relativePath] = content;
            return Task.CompletedTask;
        }

        public Task<byte[]?> LoadAsync(string relativePath, CancellationToken cancellationToken = default) =>
            Task.FromResult(Saved.TryGetValue(relativePath, out var content) ? content : null);

        public Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default) =>
            Task.FromResult(Saved.TryGetValue(relativePath, out var content) && content.Length > 0);
    }
}
