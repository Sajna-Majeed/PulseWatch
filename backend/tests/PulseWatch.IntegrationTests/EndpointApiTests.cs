using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using PulseWatch.Application.Common;
using PulseWatch.Application.Contracts.Endpoints;

namespace PulseWatch.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class EndpointApiTests : IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly List<Guid> _createdIds = [];

    public EndpointApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        foreach (var id in _createdIds)
        {
            await _client.DeleteAsync($"/api/endpoints/{id}");
        }
    }

    [Fact]
    public async Task CreateGetUpdateDisableEnableAndDelete_WorkEndToEnd()
    {
        var name = $"API Test {Guid.NewGuid():N}";
        var createResponse = await _client.PostAsJsonAsync("/api/endpoints", new CreateEndpointRequest
        {
            Name = name,
            BaseUrl = $"https://api.example.com/{Guid.NewGuid():N}",
            HttpMethod = "GET",
            Description = "Integration test endpoint"
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<ApiResponse<EndpointDto>>();
        Assert.NotNull(created?.Data);
        _createdIds.Add(created.Data.Id);

        var getResponse = await _client.GetAsync($"/api/endpoints/{created.Data.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var updateResponse = await _client.PutAsJsonAsync($"/api/endpoints/{created.Data.Id}", new UpdateEndpointRequest
        {
            Name = $"{name} Updated",
            BaseUrl = created.Data.BaseUrl,
            HttpMethod = "POST",
            Description = "Updated"
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<ApiResponse<EndpointDto>>();
        Assert.Equal("POST", updated?.Data?.HttpMethod);

        var disableResponse = await _client.PostAsync($"/api/endpoints/{created.Data.Id}/disable", content: null);
        var disabled = await disableResponse.Content.ReadFromJsonAsync<ApiResponse<EndpointDto>>();
        Assert.Equal(HttpStatusCode.OK, disableResponse.StatusCode);
        Assert.False(disabled?.Data?.IsActive);

        var enableResponse = await _client.PostAsync($"/api/endpoints/{created.Data.Id}/enable", content: null);
        var enabled = await enableResponse.Content.ReadFromJsonAsync<ApiResponse<EndpointDto>>();
        Assert.True(enabled?.Data?.IsActive);

        var deleteResponse = await _client.DeleteAsync($"/api/endpoints/{created.Data.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        _createdIds.Remove(created.Data.Id);

        var missingResponse = await _client.GetAsync($"/api/endpoints/{created.Data.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    [Fact]
    public async Task Create_WhenNameIsMissing_ReturnsBadRequestEnvelope()
    {
        var response = await _client.PostAsJsonAsync("/api/endpoints", new CreateEndpointRequest
        {
            BaseUrl = "https://api.example.com/missing-name",
            HttpMethod = "GET"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(payload);
        Assert.False(payload.Success);
        Assert.Contains("Name is required.", payload.Errors);
    }

    [Fact]
    public async Task Create_WhenUrlIsUnsafe_ReturnsBadRequestEnvelope()
    {
        var response = await _client.PostAsJsonAsync("/api/endpoints", new CreateEndpointRequest
        {
            Name = $"Unsafe {Guid.NewGuid():N}",
            BaseUrl = "http://127.0.0.1/health",
            HttpMethod = "GET"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.Contains("URL host is not allowed for monitoring.", payload!.Errors);
    }

    [Fact]
    public async Task Create_WhenNameIsDuplicated_ReturnsConflict()
    {
        var name = $"Duplicate {Guid.NewGuid():N}";
        var first = await CreateEndpointAsync(name, $"https://api.example.com/{Guid.NewGuid():N}");
        _createdIds.Add(first.Id);

        var response = await _client.PostAsJsonAsync("/api/endpoints", new CreateEndpointRequest
        {
            Name = name,
            BaseUrl = $"https://api.example.com/{Guid.NewGuid():N}",
            HttpMethod = "GET"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsPagedEnvelope()
    {
        var response = await _client.GetAsync("/api/endpoints?page=1&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResult<EndpointDto>>>();
        Assert.NotNull(payload?.Data);
        Assert.Equal(1, payload.Data.Page);
        Assert.Equal(2, payload.Data.PageSize);
        Assert.True(payload.Data.TotalCount >= payload.Data.Items.Count);
        Assert.True(payload.Data.Items.Count <= 2);
    }

    [Fact]
    public async Task Delete_WhenEndpointHasHistory_ReturnsConflict()
    {
        var paymentsResponse = await _client.GetAsync("/api/endpoints?search=Payments%20API&page=1&pageSize=10");
        var payments = await paymentsResponse.Content.ReadFromJsonAsync<ApiResponse<PagedResult<EndpointDto>>>();
        var endpoint = payments?.Data?.Items.SingleOrDefault(item => item.Name == "Payments API");
        Assert.NotNull(endpoint);

        var deleteResponse = await _client.DeleteAsync($"/api/endpoints/{endpoint.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deleteResponse.StatusCode);
    }

    private async Task<EndpointDto> CreateEndpointAsync(string name, string url)
    {
        var response = await _client.PostAsJsonAsync("/api/endpoints", new CreateEndpointRequest
        {
            Name = name,
            BaseUrl = url,
            HttpMethod = "GET"
        });

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<EndpointDto>>();
        return payload!.Data!;
    }
}
