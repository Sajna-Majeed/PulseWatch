namespace PulseWatch.Infrastructure.Options;

public sealed class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";
    public string PulseWatch { get; set; } = string.Empty;
}
