using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Endpoints;
using PulseWatch.Application.Validation;

namespace PulseWatch.UnitTests;

public sealed class EndpointRequestValidatorTests
{
    [Fact]
    public void ValidateCreate_WhenNameIsMissing_ThrowsValidationException()
    {
        var request = new CreateEndpointRequest
        {
            Name = " ",
            BaseUrl = "https://api.example.com/health",
            HttpMethod = "GET"
        };

        var exception = Assert.Throws<ValidationException>(() => EndpointRequestValidator.ValidateCreate(request));
        Assert.Contains("Name is required.", exception.Errors);
    }

    [Fact]
    public void ValidateCreate_WhenMethodIsUnsupported_ThrowsValidationException()
    {
        var request = new CreateEndpointRequest
        {
            Name = "Payments",
            BaseUrl = "https://api.example.com/health",
            HttpMethod = "TRACE"
        };

        var exception = Assert.Throws<ValidationException>(() => EndpointRequestValidator.ValidateCreate(request));
        Assert.Contains("HTTP method is not supported.", exception.Errors);
    }

    [Fact]
    public void NormalizeListQuery_WhenPageSizeIsTooLarge_ThrowsValidationException()
    {
        var exception = Assert.Throws<ValidationException>(() =>
            EndpointRequestValidator.NormalizeListQuery(new EndpointListQuery { PageSize = 250 }));

        Assert.Contains("Page size must be 100 or fewer.", exception.Errors);
    }
}
