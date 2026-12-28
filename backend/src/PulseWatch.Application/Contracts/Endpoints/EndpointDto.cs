namespace PulseWatch.Application.Contracts.Endpoints;

public sealed class EndpointDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string BaseUrl { get; init; }
    public required string HttpMethod { get; init; }
    public string? Description { get; init; }
    public required bool IsActive { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime UpdatedAt { get; init; }
}
