using Microsoft.AspNetCore.Mvc;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Common;
using PulseWatch.Application.Contracts.Models;

namespace PulseWatch.API.Controllers;

[ApiController]
[Route("api/models")]
public sealed class ModelsController : ControllerBase
{
    private readonly IModelManagementService _models;

    public ModelsController(IModelManagementService models)
    {
        _models = models;
    }

    [HttpPost("train")]
    [ProducesResponseType(typeof(ApiResponse<ModelRunDto>), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ModelRunDto>>> StartTraining(
        [FromBody] StartTrainingJobRequest request,
        CancellationToken cancellationToken)
    {
        var job = await _models.StartTrainingJobAsync(request, cancellationToken);
        return Accepted(ApiResponse<ModelRunDto>.Ok(job, "Training job accepted."));
    }

    [HttpGet("jobs/{jobId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ModelRunDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ModelRunDto>>> GetJobStatus(
        Guid jobId,
        CancellationToken cancellationToken)
    {
        var job = await _models.GetJobStatusAsync(jobId, cancellationToken);
        return Ok(ApiResponse<ModelRunDto>.Ok(job));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ModelRunDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ModelRunDto>>>> List(
        [FromQuery] string? modelType,
        [FromQuery] Guid? endpointId,
        CancellationToken cancellationToken)
    {
        var rows = await _models.ListModelsAsync(modelType, endpointId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<ModelRunDto>>.Ok(rows));
    }

    [HttpGet("{modelRunId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ModelRunDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ModelRunDto>>> Get(
        Guid modelRunId,
        CancellationToken cancellationToken)
    {
        var model = await _models.GetModelAsync(modelRunId, cancellationToken);
        return Ok(ApiResponse<ModelRunDto>.Ok(model));
    }

    [HttpGet("{modelRunId:guid}/evaluation")]
    [ProducesResponseType(typeof(ApiResponse<ModelEvaluationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ModelEvaluationDto>>> GetEvaluation(
        Guid modelRunId,
        CancellationToken cancellationToken)
    {
        var evaluation = await _models.GetEvaluationAsync(modelRunId, cancellationToken);
        return Ok(ApiResponse<ModelEvaluationDto>.Ok(evaluation));
    }
}
