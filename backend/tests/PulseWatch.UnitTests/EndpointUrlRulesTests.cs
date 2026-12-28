using PulseWatch.Domain.Endpoints;

namespace PulseWatch.UnitTests;

public sealed class EndpointUrlRulesTests
{
    [Theory]
    [InlineData("https://api.example.com/health")]
    [InlineData("http://status.example.org/v1")]
    [InlineData("https://api.example.local/payments")]
    public void TryValidate_AcceptsSupportedPublicUrls(string url)
    {
        var valid = EndpointUrlRules.TryValidate(url, out var uri, out var error);

        Assert.True(valid);
        Assert.NotNull(uri);
        Assert.Null(error);
    }

    [Theory]
    [InlineData(null, "URL is required.")]
    [InlineData("", "URL is required.")]
    [InlineData("not-a-url", "URL must be an absolute HTTP or HTTPS address.")]
    [InlineData("ftp://api.example.com", "Only HTTP and HTTPS URLs are supported.")]
    [InlineData("file:///etc/passwd", "Only HTTP and HTTPS URLs are supported.")]
    [InlineData("https://user:pass@api.example.com", "URLs must not contain credentials.")]
    [InlineData("http://localhost/health", "URL host is not allowed for monitoring.")]
    [InlineData("http://127.0.0.1/health", "URL host is not allowed for monitoring.")]
    [InlineData("http://10.0.0.8/health", "URL host is not allowed for monitoring.")]
    [InlineData("http://192.168.1.20/health", "URL host is not allowed for monitoring.")]
    [InlineData("http://169.254.169.254/latest/meta-data", "URL host is not allowed for monitoring.")]
    [InlineData("http://2130706433/", "URL host is not allowed for monitoring.")]
    [InlineData("http://0x7f000001/", "URL host is not allowed for monitoring.")]
    [InlineData("http://127.1/", "URL host is not allowed for monitoring.")]
    [InlineData("http://[::1]/", "URL host is not allowed for monitoring.")]
    [InlineData("http://[::ffff:127.0.0.1]/", "URL host is not allowed for monitoring.")]
    [InlineData("http://[::ffff:10.0.0.8]/", "URL host is not allowed for monitoring.")]
    [InlineData("http://[::ffff:169.254.169.254]/", "URL host is not allowed for monitoring.")]
    [InlineData("http://[fc00::1]/", "URL host is not allowed for monitoring.")]
    public void TryValidate_RejectsUnsafeOrInvalidUrls(string? url, string expectedError)
    {
        var valid = EndpointUrlRules.TryValidate(url, out var uri, out var error);

        Assert.False(valid);
        Assert.Null(uri);
        Assert.Equal(expectedError, error);
    }
}
