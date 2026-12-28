using Microsoft.AspNetCore.Mvc;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Common;
using PulseWatch.Application.Contracts;

namespace PulseWatch.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HealthController : ControllerBase
{
    private readonly IHealthService _healthService;

    public HealthController(IHealthService healthService)
    {
        _healthService = healthService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<HealthStatusDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<HealthStatusDto>>> Get(CancellationToken cancellationToken)
    {
        var status = await _healthService.GetStatusAsync(cancellationToken);
        return Ok(ApiResponse<HealthStatusDto>.Ok(status));
    }
}
