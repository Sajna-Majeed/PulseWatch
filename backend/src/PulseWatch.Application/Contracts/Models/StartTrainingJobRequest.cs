namespace PulseWatch.Application.Contracts.Models;

public sealed class StartTrainingJobRequest
{
    public Guid EndpointId { get; set; }
    public string ModelType { get; set; } = string.Empty;
}
