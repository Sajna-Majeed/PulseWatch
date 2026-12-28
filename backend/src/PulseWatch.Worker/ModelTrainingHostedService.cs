using Microsoft.Extensions.Options;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Options;

namespace PulseWatch.Worker;

public sealed class ModelTrainingHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<ModelManagementOptions> _options;
    private readonly ILogger<ModelTrainingHostedService> _logger;

    public ModelTrainingHostedService(
        IServiceScopeFactory scopeFactory,
        IOptions<ModelManagementOptions> options,
        ILogger<ModelTrainingHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (_options.Value.Enabled)
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    var processor = scope.ServiceProvider.GetRequiredService<IModelTrainingProcessor>();
                    while (await processor.ProcessNextAsync(stoppingToken))
                    {
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Model training processor failed. The worker will retry.");
            }

            var delay = TimeSpan.FromSeconds(Math.Max(1, _options.Value.PollIntervalSeconds));
            await Task.Delay(delay, stoppingToken);
        }
    }
}
