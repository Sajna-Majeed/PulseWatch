using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Endpoints;
using PulseWatch.Domain.Endpoints;

namespace PulseWatch.Application.Validation;

public static class EndpointRequestValidator
{
    public const int MaxNameLength = 200;
    public const int MaxDescriptionLength = 1000;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static void ValidateCreate(CreateEndpointRequest request)
    {
        var errors = new List<string>();
        ValidateName(request.Name, errors);
        ValidateUrl(request.BaseUrl, errors);
        ValidateMethod(request.HttpMethod, errors);
        ValidateDescription(request.Description, errors);
        ThrowIfInvalid(errors);
    }

    public static void ValidateUpdate(UpdateEndpointRequest request)
    {
        var errors = new List<string>();
        ValidateName(request.Name, errors);
        ValidateUrl(request.BaseUrl, errors);
        ValidateMethod(request.HttpMethod, errors);
        ValidateDescription(request.Description, errors);
        ThrowIfInvalid(errors);
    }

    public static EndpointListQuery NormalizeListQuery(EndpointListQuery query)
    {
        var errors = new List<string>();
        var page = query.Page <= 0 ? 1 : query.Page;
        var pageSize = query.PageSize <= 0 ? DefaultPageSize : query.PageSize;

        if (pageSize > MaxPageSize)
        {
            errors.Add($"Page size must be {MaxPageSize} or fewer.");
        }

        ThrowIfInvalid(errors);

        return new EndpointListQuery
        {
            Page = page,
            PageSize = pageSize,
            IsActive = query.IsActive,
            Search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim()
        };
    }

    private static void ValidateName(string? name, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add("Name is required.");
            return;
        }

        if (name.Trim().Length > MaxNameLength)
        {
            errors.Add($"Name must be {MaxNameLength} characters or fewer.");
        }
    }

    private static void ValidateUrl(string? url, List<string> errors)
    {
        if (!EndpointUrlRules.TryValidate(url, out _, out var error) && error is not null)
        {
            errors.Add(error);
        }
    }

    private static void ValidateMethod(string? method, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(method))
        {
            errors.Add("HTTP method is required.");
            return;
        }

        if (!SupportedHttpMethods.IsSupported(method))
        {
            errors.Add("HTTP method is not supported.");
        }
    }

    private static void ValidateDescription(string? description, List<string> errors)
    {
        if (description is not null && description.Trim().Length > MaxDescriptionLength)
        {
            errors.Add($"Description must be {MaxDescriptionLength} characters or fewer.");
        }
    }

    private static void ThrowIfInvalid(List<string> errors)
    {
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }
}
