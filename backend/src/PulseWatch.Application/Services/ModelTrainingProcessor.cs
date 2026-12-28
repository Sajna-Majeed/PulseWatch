using System.Text.Json;
using Microsoft.Extensions.Logging;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Domain.Enums;
using PulseWatch.Domain.Models;

namespace PulseWatch.Application.Services;

public sealed class ModelTrainingProcessor : IModelTrainingProcessor
{
    private readonly IModelRunRepository _modelRuns;
    private readonly IAnomalyDetectionService _anomalyDetection;
    private readonly ITrafficForecastService _forecasting;
    private readonly IModelArtifactStore _artifacts;
    private readonly ILogger<ModelTrainingProcessor> _logger;

    public ModelTrainingProcessor(
        IModelRunRepository modelRuns,
        IAnomalyDetectionService anomalyDetection,
        ITrafficForecastService forecasting,
        IModelArtifactStore artifacts,
        ILogger<ModelTrainingProcessor> logger)
    {
        _modelRuns = modelRuns;
        _anomalyDetection = anomalyDetection;
        _forecasting = forecasting;
        _artifacts = artifacts;
        _logger = logger;
    }

    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default)
    {
        var job = await _modelRuns.TryClaimNextPendingAsync(cancellationToken);
        if (job is null)
        {
            return false;
        }

        try
        {
            if (job.ModelType == ModelTypes.ResponseTimeAnomaly)
            {
                await _anomalyDetection.RetrainQueuedAsync(job.Id, cancellationToken);
            }
            else if (job.ModelType == ModelTypes.TrafficForecast)
            {
                await _forecasting.TrainQueuedAsync(job.Id, cancellationToken);
            }
            else
            {
                throw new InvalidOperationException($"Model type {job.ModelType} cannot be trained.");
            }

            var completed = await _modelRuns.GetByIdAsync(job.Id, cancellationToken)
                ?? throw new InvalidOperationException("The training job disappeared after processing.");
            var artifactExists = completed.ModelPath is not null
                && await _artifacts.ExistsAsync(completed.ModelPath, cancellationToken);

            if (!ModelActivationRules.CanActivate(completed, artifactExists))
            {
                completed.Status = ModelRunStatuses.Failed;
                completed.IsActive = false;
                completed.TrainingCompletedAt = DateTime.UtcNow;
                completed.EvaluationMetrics = JsonSerializer.Serialize(new
                {
                    error = "The trained model is incomplete and was not activated."
                });
                await _modelRuns.UpdateAsync(completed, cancellationToken);
                _logger.LogWarning("Training job {JobId} finished without a complete activatable model.", job.Id);
            }

            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            job.Status = ModelRunStatuses.Failed;
            job.IsActive = false;
            job.TrainingCompletedAt = DateTime.UtcNow;
            job.EvaluationMetrics = JsonSerializer.Serialize(new { error = ReadFailureReason(ex) });
            await _modelRuns.UpdateAsync(job, cancellationToken);
            _logger.LogError(ex, "Training job {JobId} failed.", job.Id);
            return true;
        }
    }

    private static string ReadFailureReason(Exception ex) =>
        ex is ApplicationExceptionBase application && application.Errors.Count > 0
            ? string.Join(" ", application.Errors)
            : ex.Message;
}
