using Microsoft.AspNetCore.Mvc;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Common;
using PulseWatch.Application.Contracts.Metrics;

namespace PulseWatch.API.Controllers;

[ApiController]
[Route("api/metrics")]
public sealed class MetricsController : ControllerBase
{
    private readonly IMetricQueryService _metrics;

    public MetricsController(IMetricQueryService metrics)
    {
        _metrics = metrics;
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(ApiResponse<MetricSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<MetricSummaryDto>>> GetSummary(
        [FromQuery] MetricQuery query,
        CancellationToken cancellationToken)
    {
        var summary = await _metrics.GetSummaryAsync(query, cancellationToken);
        return Ok(ApiResponse<MetricSummaryDto>.Ok(summary));
    }

    [HttpGet("history")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MetricHistoryPointDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MetricHistoryPointDto>>>> GetHistory(
        [FromQuery] MetricQuery query,
        CancellationToken cancellationToken)
    {
        var rows = await _metrics.GetHistoryAsync(query, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<MetricHistoryPointDto>>.Ok(rows));
    }
}
