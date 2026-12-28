namespace PulseWatch.Domain.Endpoints;

public static class SupportedHttpMethods
{
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS"
    };

    public static bool IsSupported(string? method) =>
        !string.IsNullOrWhiteSpace(method) && All.Contains(method.Trim());

    public static string Normalize(string method) => method.Trim().ToUpperInvariant();
}
