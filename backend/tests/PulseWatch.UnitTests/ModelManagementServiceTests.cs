using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Models;
using PulseWatch.Application.Services;
using PulseWatch.Domain.Entities;
using PulseWatch.Domain.Enums;
using PulseWatch.Domain.Models;

namespace PulseWatch.UnitTests;

public sealed class ModelManagementServiceTests
{
    [Fact]
    public async Task StartTrainingJobAsync_CreatesPendingInactiveVersion()
    {
        var endpoint = CreateEndpoint();
        var modelRuns = new FakeModelRunRepository();
        var service = new ModelManagementService(new FakeEndpointRepository(endpoint), modelRuns);

        var job = await service.StartTrainingJobAsync(new StartTrainingJobRequest
        {
            EndpointId = endpoint.Id,
            ModelType = ModelTypes.TrafficForecast
        });

        Assert.Equal(ModelRunStatuses.Pending, job.Status);
        Assert.False(job.IsActive);
        Assert.Equal(1, job.ModelVersion);
        Assert.Single(modelRuns.Items);
        Assert.Null(modelRuns.Items[0].ModelPath);
    }

    [Fact]
    public async Task StartTrainingJobAsync_RejectsSecondOpenJob()
    {
        var endpoint = CreateEndpoint();
        var service = new ModelManagementService(new FakeEndpointRepository(endpoint), new FakeModelRunRepository());
        var request = new StartTrainingJobRequest
        {
            EndpointId = endpoint.Id,
            ModelType = ModelTypes.ResponseTimeAnomaly
        };

        await service.StartTrainingJobAsync(request);
        await Assert.ThrowsAsync<ConflictException>(() => service.StartTrainingJobAsync(request));
    }

    [Fact]
    public async Task Retrain_CreatesANewVersionAfterThePreviousJobFinishes()
    {
        var endpoint = CreateEndpoint();
        var modelRuns = new FakeModelRunRepository();
        var service = new ModelManagementService(new FakeEndpointRepository(endpoint), modelRuns);
        var request = new StartTrainingJobRequest
        {
            EndpointId = endpoint.Id,
            ModelType = ModelTypes.TrafficForecast
        };

        var first = await service.StartTrainingJobAsync(request);
        modelRuns.Items[0].Status = ModelRunStatuses.Succeeded;
        var second = await service.StartTrainingJobAsync(request);

        Assert.Equal(1, first.ModelVersion);
        Assert.Equal(2, second.ModelVersion);
        Assert.Equal(2, modelRuns.Items.Count);
    }

    [Fact]
    public async Task ListAndDetails_DoNotExposeModelPaths()
    {
        var endpoint = CreateEndpoint();
        var modelRuns = new FakeModelRunRepository();
        modelRuns.Items.Add(new ModelRun
        {
            Id = Guid.NewGuid(),
            EndpointId = endpoint.Id,
            ModelType = ModelTypes.TrafficForecast,
            ModelVersion = 1,
            ModelPath = "traffic-forecast/secret/v1/model.zip",
            TrainingStartedAt = DateTime.UtcNow,
            TrainingCompletedAt = DateTime.UtcNow,
            TrainingRecordCount = 120,
            EvaluationMetrics = """{"evaluation":{"meanAbsoluteError":1.2},"modelPath":"secret"}""",
            Status = ModelRunStatuses.Succeeded,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        var service = new ModelManagementService(new FakeEndpointRepository(endpoint), modelRuns);

        var listed = Assert.Single(await service.ListModelsAsync(ModelTypes.TrafficForecast, endpoint.Id));
        var details = await service.GetModelAsync(listed.Id);
        var evaluation = await service.GetEvaluationAsync(listed.Id);
        var json = System.Text.Json.JsonSerializer.Serialize(new { listed, details, evaluation });

        Assert.DoesNotContain("secret", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("model.zip", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("modelPath", evaluation.EvaluationJson ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CanActivate_RejectsIncompleteModels()
    {
        var incomplete = new ModelRun
        {
            Status = ModelRunStatuses.Training,
            ModelPath = "traffic-forecast/v1/model.zip",
            TrainingCompletedAt = null,
            TrainingRecordCount = 120
        };

        Assert.False(ModelActivationRules.CanActivate(incomplete, artifactExists: true));
        Assert.False(ModelActivationRules.CanActivate(
            new ModelRun
            {
                Status = ModelRunStatuses.Succeeded,
                ModelPath = "traffic-forecast/v1/model.zip",
                TrainingCompletedAt = DateTime.UtcNow,
                TrainingRecordCount = 120
            },
            artifactExists: false));
        Assert.True(ModelActivationRules.CanActivate(
            new ModelRun
            {
                Status = ModelRunStatuses.Succeeded,
                ModelPath = "traffic-forecast/v1/model.zip",
                TrainingCompletedAt = DateTime.UtcNow,
                TrainingRecordCount = 120
            },
            artifactExists: true));
    }

    private static MonitoredEndpoint CreateEndpoint() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Payments API",
        BaseUrl = "https://api.example.local/payments",
        HttpMethod = "GET",
        IsActive = true,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    private sealed class FakeEndpointRepository(MonitoredEndpoint endpoint) : IMonitoredEndpointRepository
    {
        public Task<MonitoredEndpoint?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(id == endpoint.Id ? endpoint : null);

        public Task<MonitoredEndpoint?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
            Task.FromResult<MonitoredEndpoint?>(null);

        public Task<MonitoredEndpoint?> GetByUrlAndMethodAsync(string baseUrl, string httpMethod, CancellationToken cancellationToken = default) =>
            Task.FromResult<MonitoredEndpoint?>(null);

        public Task<IReadOnlyList<MonitoredEndpoint>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MonitoredEndpoint>>([endpoint]);

        public Task<IReadOnlyList<MonitoredEndpoint>> ListActiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MonitoredEndpoint>>([endpoint]);

        public Task<(IReadOnlyList<MonitoredEndpoint> Items, int TotalCount)> ListPagedAsync(
            string? search, bool? isActive, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<MonitoredEndpoint>, int)>(([endpoint], 1));

        public Task<bool> HasDependentDataAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task InsertAsync(MonitoredEndpoint item, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(MonitoredEndpoint item, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    internal sealed class FakeModelRunRepository : IModelRunRepository
    {
        public List<ModelRun> Items { get; } = [];

        public Task<ModelRun?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(item => item.Id == id));

        public Task<ModelRun?> GetActiveAsync(string modelType, Guid? endpointId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.LastOrDefault(item => item.ModelType == modelType && item.EndpointId == endpointId && item.IsActive));

        public Task<IReadOnlyList<ModelRun>> ListAsync(string? modelType, CancellationToken cancellationToken = default) =>
            ListAsync(modelType, null, cancellationToken);

        public Task<IReadOnlyList<ModelRun>> ListAsync(string? modelType, Guid? endpointId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ModelRun>>(Items
                .Where(item => (modelType is null || item.ModelType == modelType) && (endpointId is null || item.EndpointId == endpointId))
                .ToList());

        public Task InsertAsync(ModelRun modelRun, CancellationToken cancellationToken = default)
        {
            Items.Add(modelRun);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(ModelRun modelRun, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<int> GetNextVersionAsync(string modelType, Guid? endpointId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Count(item => item.ModelType == modelType && item.EndpointId == endpointId) + 1);

        public Task DeactivateActiveAsync(string modelType, Guid? endpointId, CancellationToken cancellationToken = default)
        {
            foreach (var item in Items.Where(run => run.ModelType == modelType && run.EndpointId == endpointId))
            {
                item.IsActive = false;
            }

            return Task.CompletedTask;
        }

        public Task<bool> HasOpenJobAsync(string modelType, Guid endpointId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(item =>
                item.ModelType == modelType
                && item.EndpointId == endpointId
                && (item.Status == ModelRunStatuses.Pending || item.Status == ModelRunStatuses.Training)));

        public Task<ModelRun?> TryClaimNextPendingAsync(CancellationToken cancellationToken = default)
        {
            var job = Items.FirstOrDefault(item => item.Status == ModelRunStatuses.Pending);
            if (job is null)
            {
                return Task.FromResult<ModelRun?>(null);
            }

            job.Status = ModelRunStatuses.Training;
            job.IsActive = false;
            job.TrainingStartedAt = DateTime.UtcNow;
            return Task.FromResult<ModelRun?>(job);
        }
    }
}
