namespace PulseWatch.Application.Abstractions;

public interface IModelArtifactStore
{
    Task SaveAsync(string relativePath, byte[] content, CancellationToken cancellationToken = default);
    Task<byte[]?> LoadAsync(string relativePath, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default);
    string GetModelPath(Guid endpointId, int modelVersion);
    string GetStatePath(Guid endpointId, int modelVersion);
    string GetForecastModelPath(Guid endpointId, int modelVersion);
}
