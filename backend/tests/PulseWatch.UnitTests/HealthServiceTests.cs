using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Services;

namespace PulseWatch.UnitTests;

public sealed class HealthServiceTests
{
    [Fact]
    public async Task GetStatusAsync_WhenDatabaseIsAvailable_ReturnsHealthy()
    {
        var service = new HealthService(new StubDatabaseHealthProbe(true));

        var result = await service.GetStatusAsync();

        Assert.Equal("Healthy", result.Status);
        Assert.Equal("Healthy", result.Api);
        Assert.Equal("Healthy", result.Database);
    }

    [Fact]
    public async Task GetStatusAsync_WhenDatabaseIsUnavailable_ReturnsDegraded()
    {
        var service = new HealthService(new StubDatabaseHealthProbe(false));

        var result = await service.GetStatusAsync();

        Assert.Equal("Degraded", result.Status);
        Assert.Equal("Healthy", result.Api);
        Assert.Equal("Unavailable", result.Database);
    }

    private sealed class StubDatabaseHealthProbe : IDatabaseHealthProbe
    {
        private readonly bool _canConnect;

        public StubDatabaseHealthProbe(bool canConnect)
        {
            _canConnect = canConnect;
        }

        public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_canConnect);
    }
}
