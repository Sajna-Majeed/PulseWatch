namespace PulseWatch.Application.Contracts.Endpoints;

public sealed class EndpointListQuery
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public bool? IsActive { get; init; }
    public string? Search { get; init; }
}
