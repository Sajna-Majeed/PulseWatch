namespace PulseWatch.Application.Contracts.Endpoints;

public sealed class CreateEndpointRequest
{
    public string? Name { get; init; }
    public string? BaseUrl { get; init; }
    public string? HttpMethod { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}
