namespace PulseWatch.ML.Options;

public sealed class ModelStorageOptions
{
    public const string SectionName = "ModelStorage";

    /// <summary>
    /// Directory for persisted ML.NET model files. Must remain outside the public web root.
    /// </summary>
    public string RootPath { get; set; } = "artifacts/models";
}
