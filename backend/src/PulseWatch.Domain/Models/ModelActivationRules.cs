using PulseWatch.Domain.Entities;
using PulseWatch.Domain.Enums;

namespace PulseWatch.Domain.Models;

public static class ModelActivationRules
{
    public static bool CanActivate(ModelRun modelRun, bool artifactExists)
    {
        return modelRun.Status == ModelRunStatuses.Succeeded
            && artifactExists
            && !string.IsNullOrWhiteSpace(modelRun.ModelPath)
            && modelRun.TrainingCompletedAt is not null
            && modelRun.TrainingRecordCount is > 0;
    }
}
