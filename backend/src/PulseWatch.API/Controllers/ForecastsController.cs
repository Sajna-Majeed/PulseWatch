using Microsoft.AspNetCore.Mvc;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Common;
using PulseWatch.Application.Contracts.Forecasts;
using PulseWatch.Application.Contracts.Models;
using PulseWatch.Domain.Enums;

namespace PulseWatch.API.Controllers;

[ApiController]
[Route("api/forecasts")]
public sealed class ForecastsController : ControllerBase
{
    private readonly ITrafficForecastService _forecastService;
    private readonly IModelManagementService _modelManagementService;

    public ForecastsController(
        ITrafficForecastService forecastService,
        IModelManagementService modelManagementService)
    {
        _forecastService = forecastService;
        _modelManagementService = modelManagementService;
    }

    [HttpPost("train/{endpointId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ModelRunDto>), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ModelRunDto>>> Train(
        Guid endpointId,
        CancellationToken cancellationToken)
    {
        var job = await _modelManagementService.StartTrainingJobAsync(
            new StartTrainingJobRequest
            {
                EndpointId = endpointId,
                ModelType = ModelTypes.TrafficForecast
            },
            cancellationToken);
        return Accepted(ApiResponse<ModelRunDto>.Ok(job, "Training job accepted."));
    }

    [HttpGet("{endpointId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ForecastPointDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ForecastPointDto>>>> GetForecasts(
        Guid endpointId,
        CancellationToken cancellationToken)
    {
        var rows = await _forecastService.GetLatestForecastsAsync(endpointId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<ForecastPointDto>>.Ok(rows));
    }

    [HttpGet("{endpointId:guid}/evaluation")]
    [ProducesResponseType(typeof(ApiResponse<ForecastEvaluationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ForecastEvaluationDto>>> GetEvaluation(
        Guid endpointId,
        CancellationToken cancellationToken)
    {
        var evaluation = await _forecastService.GetLatestEvaluationAsync(endpointId, cancellationToken);
        return Ok(ApiResponse<ForecastEvaluationDto>.Ok(evaluation));
    }
}
