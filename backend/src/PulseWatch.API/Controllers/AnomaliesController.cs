using Microsoft.AspNetCore.Mvc;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Common;
using PulseWatch.Application.Contracts.Anomalies;

namespace PulseWatch.API.Controllers;

[ApiController]
[Route("api/anomalies")]
public sealed class AnomaliesController : ControllerBase
{
    private readonly IAnomalyDetectionService _anomalyDetectionService;

    public AnomaliesController(IAnomalyDetectionService anomalyDetectionService)
    {
        _anomalyDetectionService = anomalyDetectionService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AnomalyEventDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AnomalyEventDto>>>> List(
        [FromQuery] Guid? endpointId,
        [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
    {
        var rows = await _anomalyDetectionService.ListRecentAsync(endpointId, take, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<AnomalyEventDto>>.Ok(rows));
    }

    [HttpPost("detect/{endpointId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AnomalyDetectionRunDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<AnomalyDetectionRunDto>>> Detect(
        Guid endpointId,
        CancellationToken cancellationToken)
    {
        var result = await _anomalyDetectionService.DetectResponseTimeAsync(endpointId, cancellationToken);
        return Ok(ApiResponse<AnomalyDetectionRunDto>.Ok(result, "Response-time anomaly detection completed."));
    }
}
