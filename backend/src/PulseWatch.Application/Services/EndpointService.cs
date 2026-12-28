using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Endpoints;
using PulseWatch.Application.Validation;
using PulseWatch.Domain.Endpoints;
using PulseWatch.Domain.Entities;

namespace PulseWatch.Application.Services;

public sealed class EndpointService : IEndpointService
{
    private readonly IMonitoredEndpointRepository _endpoints;
    private readonly IUnitOfWork _unitOfWork;

    public EndpointService(IMonitoredEndpointRepository endpoints, IUnitOfWork unitOfWork)
    {
        _endpoints = endpoints;
        _unitOfWork = unitOfWork;
    }

    public async Task<EndpointDto> CreateAsync(CreateEndpointRequest request, CancellationToken cancellationToken = default)
    {
        EndpointRequestValidator.ValidateCreate(request);

        var name = request.Name!.Trim();
        var baseUrl = NormalizeUrl(request.BaseUrl!);
        var method = SupportedHttpMethods.Normalize(request.HttpMethod!);

        await EnsureUniqueAsync(name, baseUrl, method, excludeId: null, cancellationToken);

        var now = DateTime.UtcNow;
        var endpoint = new MonitoredEndpoint
        {
            Id = Guid.NewGuid(),
            Name = name,
            BaseUrl = baseUrl,
            HttpMethod = method,
            Description = NormalizeDescription(request.Description),
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _unitOfWork.ExecuteInTransactionAsync(
            async ct => await _endpoints.InsertAsync(endpoint, ct),
            cancellationToken);

        return Map(endpoint);
    }

    public async Task<PagedResult<EndpointDto>> ListAsync(EndpointListQuery query, CancellationToken cancellationToken = default)
    {
        var normalized = EndpointRequestValidator.NormalizeListQuery(query);
        var skip = (normalized.Page - 1) * normalized.PageSize;
        var (items, totalCount) = await _endpoints.ListPagedAsync(
            normalized.Search,
            normalized.IsActive,
            skip,
            normalized.PageSize,
            cancellationToken);

        return new PagedResult<EndpointDto>
        {
            Items = items.Select(Map).ToList(),
            Page = normalized.Page,
            PageSize = normalized.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<EndpointDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var endpoint = await RequireEndpointAsync(id, cancellationToken);
        return Map(endpoint);
    }

    public async Task<EndpointDto> UpdateAsync(Guid id, UpdateEndpointRequest request, CancellationToken cancellationToken = default)
    {
        EndpointRequestValidator.ValidateUpdate(request);

        var endpoint = await RequireEndpointAsync(id, cancellationToken);
        var name = request.Name!.Trim();
        var baseUrl = NormalizeUrl(request.BaseUrl!);
        var method = SupportedHttpMethods.Normalize(request.HttpMethod!);

        await EnsureUniqueAsync(name, baseUrl, method, endpoint.Id, cancellationToken);

        endpoint.Name = name;
        endpoint.BaseUrl = baseUrl;
        endpoint.HttpMethod = method;
        endpoint.Description = NormalizeDescription(request.Description);
        endpoint.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.ExecuteInTransactionAsync(
            async ct => await _endpoints.UpdateAsync(endpoint, ct),
            cancellationToken);

        return Map(endpoint);
    }

    public Task<EndpointDto> EnableAsync(Guid id, CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, isActive: true, cancellationToken);

    public Task<EndpointDto> DisableAsync(Guid id, CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, isActive: false, cancellationToken);

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var endpoint = await RequireEndpointAsync(id, cancellationToken);
        if (await _endpoints.HasDependentDataAsync(endpoint.Id, cancellationToken))
        {
            throw new ConflictException(
                "The endpoint cannot be deleted because monitoring history or model data still exists. Disable monitoring instead.");
        }

        await _unitOfWork.ExecuteInTransactionAsync(
            async ct => await _endpoints.DeleteAsync(endpoint.Id, ct),
            cancellationToken);
    }

    private async Task<EndpointDto> SetActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        var endpoint = await RequireEndpointAsync(id, cancellationToken);
        if (endpoint.IsActive == isActive)
        {
            return Map(endpoint);
        }

        endpoint.IsActive = isActive;
        endpoint.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.ExecuteInTransactionAsync(
            async ct => await _endpoints.UpdateAsync(endpoint, ct),
            cancellationToken);

        return Map(endpoint);
    }

    private async Task EnsureUniqueAsync(
        string name,
        string baseUrl,
        string httpMethod,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var byName = await _endpoints.GetByNameAsync(name, cancellationToken);
        if (byName is not null && byName.Id != excludeId)
        {
            throw new ConflictException("An endpoint with the same name already exists.");
        }

        var byTarget = await _endpoints.GetByUrlAndMethodAsync(baseUrl, httpMethod, cancellationToken);
        if (byTarget is not null && byTarget.Id != excludeId)
        {
            throw new ConflictException("An endpoint with the same URL and HTTP method already exists.");
        }
    }

    private async Task<MonitoredEndpoint> RequireEndpointAsync(Guid id, CancellationToken cancellationToken)
    {
        var endpoint = await _endpoints.GetByIdAsync(id, cancellationToken);
        return endpoint ?? throw new NotFoundException("The endpoint was not found.");
    }

    private static string NormalizeUrl(string url)
    {
        EndpointUrlRules.TryValidate(url, out var uri, out _);
        return uri!.AbsoluteUri.TrimEnd('/');
    }

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    private static EndpointDto Map(MonitoredEndpoint endpoint) => new()
    {
        Id = endpoint.Id,
        Name = endpoint.Name,
        BaseUrl = endpoint.BaseUrl,
        HttpMethod = endpoint.HttpMethod,
        Description = endpoint.Description,
        IsActive = endpoint.IsActive,
        CreatedAt = DateTime.SpecifyKind(endpoint.CreatedAt, DateTimeKind.Utc),
        UpdatedAt = DateTime.SpecifyKind(endpoint.UpdatedAt, DateTimeKind.Utc)
    };
}
