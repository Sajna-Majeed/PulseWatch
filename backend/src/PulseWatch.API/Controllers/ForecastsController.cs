using Microsoft.AspNetCore.Mvc;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Common;
using PulseWatch.Application.Contracts.Forecasts;

namespace PulseWatch.API.Controllers;

[ApiController]
[Route("api/forecasts")]
public sealed class ForecastsController : ControllerBase
{
    private readonly ITrafficForecastService _forecastService;

    public ForecastsController(ITrafficForecastService forecastService)
    {
        _forecastService = forecastService;
    }

    [HttpPost("train/{endpointId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TrafficForecastRunDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TrafficForecastRunDto>>> Train(
        Guid endpointId,
        CancellationToken cancellationToken)
    {
        var result = await _forecastService.TrainAndForecastAsync(endpointId, cancellationToken);
        return Ok(ApiResponse<TrafficForecastRunDto>.Ok(result, "Traffic forecasting completed."));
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
