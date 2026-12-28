using System.Text.Json;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Models;
using PulseWatch.Domain.Entities;
using PulseWatch.Domain.Enums;

namespace PulseWatch.Application.Services;

public sealed class ModelManagementService : IModelManagementService
{
    private static readonly HashSet<string> TrainableTypes =
    [
        ModelTypes.ResponseTimeAnomaly,
        ModelTypes.TrafficForecast
    ];

    private readonly IMonitoredEndpointRepository _endpoints;
    private readonly IModelRunRepository _modelRuns;

    public ModelManagementService(
        IMonitoredEndpointRepository endpoints,
        IModelRunRepository modelRuns)
    {
        _endpoints = endpoints;
        _modelRuns = modelRuns;
    }

    public async Task<ModelRunDto> StartTrainingJobAsync(
        StartTrainingJobRequest request,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await _endpoints.GetByIdAsync(request.EndpointId, cancellationToken)
            ?? throw new NotFoundException("The endpoint was not found.");

        if (!TrainableTypes.Contains(request.ModelType))
        {
            throw new ValidationException(["Model type must be ResponseTimeAnomaly or TrafficForecast."]);
        }

        if (await _modelRuns.HasOpenJobAsync(request.ModelType, endpoint.Id, cancellationToken))
        {
            throw new ConflictException("A training job is already pending or running for this endpoint and model type.");
        }

        var now = DateTime.UtcNow;
        var modelRun = new ModelRun
        {
            Id = Guid.NewGuid(),
            ModelType = request.ModelType,
            ModelVersion = await _modelRuns.GetNextVersionAsync(request.ModelType, endpoint.Id, cancellationToken),
            TrainingStartedAt = now,
            Status = ModelRunStatuses.Pending,
            IsActive = false,
            EndpointId = endpoint.Id,
            CreatedAt = now
        };

        await _modelRuns.InsertAsync(modelRun, cancellationToken);
        return Map(modelRun);
    }

    public async Task<ModelRunDto> GetJobStatusAsync(Guid jobId, CancellationToken cancellationToken = default) =>
        Map(await GetRequiredRunAsync(jobId, cancellationToken));

    public async Task<IReadOnlyList<ModelRunDto>> ListModelsAsync(
        string? modelType,
        Guid? endpointId,
        CancellationToken cancellationToken = default)
    {
        var rows = await _modelRuns.ListAsync(modelType, endpointId, cancellationToken);
        return rows.Select(Map).ToList();
    }

    public async Task<ModelRunDto> GetModelAsync(Guid modelRunId, CancellationToken cancellationToken = default) =>
        Map(await GetRequiredRunAsync(modelRunId, cancellationToken));

    public async Task<ModelEvaluationDto> GetEvaluationAsync(Guid modelRunId, CancellationToken cancellationToken = default)
    {
        var modelRun = await GetRequiredRunAsync(modelRunId, cancellationToken);
        return new ModelEvaluationDto
        {
            ModelRunId = modelRun.Id,
            EndpointId = modelRun.EndpointId,
            ModelType = modelRun.ModelType,
            ModelVersion = modelRun.ModelVersion,
            Status = modelRun.Status,
            EvaluationJson = SanitizeEvaluation(modelRun.EvaluationMetrics)
        };
    }

    private async Task<ModelRun> GetRequiredRunAsync(Guid modelRunId, CancellationToken cancellationToken) =>
        await _modelRuns.GetByIdAsync(modelRunId, cancellationToken)
        ?? throw new NotFoundException("The model run was not found.");

    private static ModelRunDto Map(ModelRun modelRun) => new()
    {
        Id = modelRun.Id,
        EndpointId = modelRun.EndpointId,
        ModelType = modelRun.ModelType,
        ModelVersion = modelRun.ModelVersion,
        Status = modelRun.Status,
        IsActive = modelRun.IsActive,
        TrainingStartedAt = DateTime.SpecifyKind(modelRun.TrainingStartedAt, DateTimeKind.Utc),
        TrainingCompletedAt = modelRun.TrainingCompletedAt is null
            ? null
            : DateTime.SpecifyKind(modelRun.TrainingCompletedAt.Value, DateTimeKind.Utc),
        TrainingRecordCount = modelRun.TrainingRecordCount,
        FailureReason = TryReadFailureReason(modelRun)
    };

    private static string? TryReadFailureReason(ModelRun modelRun)
    {
        if (modelRun.Status != ModelRunStatuses.Failed || string.IsNullOrWhiteSpace(modelRun.EvaluationMetrics))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(modelRun.EvaluationMetrics);
            return document.RootElement.TryGetProperty("error", out var error) ? error.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? SanitizeEvaluation(string? evaluationMetrics)
    {
        if (string.IsNullOrWhiteSpace(evaluationMetrics))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(evaluationMetrics);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return evaluationMetrics;
            }

            var filtered = document.RootElement.EnumerateObject()
                .Where(property => !property.Name.Contains("path", StringComparison.OrdinalIgnoreCase)
                    && !property.Name.Contains("artifact", StringComparison.OrdinalIgnoreCase))
                .ToDictionary(property => property.Name, property => property.Value.Clone());
            return JsonSerializer.Serialize(filtered);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
