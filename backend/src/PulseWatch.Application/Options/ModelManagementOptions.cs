namespace PulseWatch.Application.Options;

public sealed class ModelManagementOptions
{
    public const string SectionName = "ModelManagement";

    public bool Enabled { get; set; } = true;
    public int PollIntervalSeconds { get; set; } = 2;
}
