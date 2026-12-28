using PulseWatch.Application.Contracts.Models;

namespace PulseWatch.Application.Abstractions;

public interface IModelManagementService
{
    Task<ModelRunDto> StartTrainingJobAsync(StartTrainingJobRequest request, CancellationToken cancellationToken = default);
    Task<ModelRunDto> GetJobStatusAsync(Guid jobId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ModelRunDto>> ListModelsAsync(string? modelType, Guid? endpointId, CancellationToken cancellationToken = default);
    Task<ModelRunDto> GetModelAsync(Guid modelRunId, CancellationToken cancellationToken = default);
    Task<ModelEvaluationDto> GetEvaluationAsync(Guid modelRunId, CancellationToken cancellationToken = default);
}
