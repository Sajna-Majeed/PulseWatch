namespace PulseWatch.Application.Abstractions;

public interface IModelTrainingProcessor
{
    Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default);
}
