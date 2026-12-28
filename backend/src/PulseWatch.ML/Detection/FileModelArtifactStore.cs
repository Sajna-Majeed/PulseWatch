using Microsoft.Extensions.Options;
using PulseWatch.Application.Abstractions;
using PulseWatch.ML.Options;

namespace PulseWatch.ML.Detection;

public sealed class FileModelArtifactStore : IModelArtifactStore
{
    private readonly string _rootPath;

    public FileModelArtifactStore(IOptions<ModelStorageOptions> options)
    {
        _rootPath = Path.GetFullPath(options.Value.RootPath);
        Directory.CreateDirectory(_rootPath);
    }

    public string GetModelPath(Guid endpointId, int modelVersion) =>
        Path.Combine("response-time", endpointId.ToString("N"), $"v{modelVersion}", "model.zip");

    public string GetStatePath(Guid endpointId, int modelVersion) =>
        Path.Combine("response-time", endpointId.ToString("N"), $"v{modelVersion}", "state.zip");

    public string GetForecastModelPath(Guid endpointId, int modelVersion) =>
        Path.Combine("traffic-forecast", endpointId.ToString("N"), $"v{modelVersion}", "model.zip");

    public async Task SaveAsync(string relativePath, byte[] content, CancellationToken cancellationToken = default)
    {
        var fullPath = Resolve(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllBytesAsync(fullPath, content, cancellationToken);
    }

    public async Task<byte[]?> LoadAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var fullPath = Resolve(relativePath);
        if (!File.Exists(fullPath))
        {
            return null;
        }

        return await File.ReadAllBytesAsync(fullPath, cancellationToken);
    }

    public Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var fullPath = Resolve(relativePath);
        return Task.FromResult(File.Exists(fullPath) && new FileInfo(fullPath).Length > 0);
    }

    private string Resolve(string relativePath)
    {
        var root = _rootPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Model artifact path is outside the configured storage root.");
        }

        return fullPath;
    }
}
