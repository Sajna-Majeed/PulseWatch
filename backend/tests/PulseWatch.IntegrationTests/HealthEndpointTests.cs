using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using PulseWatch.Application.Common;
using PulseWatch.Application.Contracts;

namespace PulseWatch.IntegrationTests;

public sealed class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public HealthEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetHealth_ReturnsConsistentEnvelope()
    {
        var response = await _client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<HealthStatusDto>>();
        Assert.NotNull(payload);
        Assert.True(payload.Success);
        Assert.NotNull(payload.Data);
        Assert.Equal("Healthy", payload.Data.Api);
        Assert.False(string.IsNullOrWhiteSpace(payload.Data.Status));
        Assert.False(string.IsNullOrWhiteSpace(payload.Data.Database));
    }
}
