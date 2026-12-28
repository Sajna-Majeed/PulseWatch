using Microsoft.AspNetCore.Mvc;
using PulseWatch.Application.Abstractions;
using PulseWatch.Application.Common;
using PulseWatch.Application.Contracts.Endpoints;

namespace PulseWatch.API.Controllers;

[ApiController]
[Route("api/endpoints")]
public sealed class EndpointsController : ControllerBase
{
    private readonly IEndpointService _endpointService;

    public EndpointsController(IEndpointService endpointService)
    {
        _endpointService = endpointService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<EndpointDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<EndpointDto>>> Create(
        [FromBody] CreateEndpointRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _endpointService.CreateAsync(request ?? new CreateEndpointRequest(), cancellationToken);
        return CreatedAtAction(
            nameof(GetById),
            new { id = created.Id },
            ApiResponse<EndpointDto>.Ok(created, "Endpoint registered."));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<EndpointDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<PagedResult<EndpointDto>>>> List(
        [FromQuery] EndpointListQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _endpointService.ListAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<EndpointDto>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<EndpointDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EndpointDto>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var endpoint = await _endpointService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<EndpointDto>.Ok(endpoint));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<EndpointDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<EndpointDto>>> Update(
        Guid id,
        [FromBody] UpdateEndpointRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _endpointService.UpdateAsync(id, request ?? new UpdateEndpointRequest(), cancellationToken);
        return Ok(ApiResponse<EndpointDto>.Ok(updated, "Endpoint updated."));
    }

    [HttpPost("{id:guid}/enable")]
    [ProducesResponseType(typeof(ApiResponse<EndpointDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EndpointDto>>> Enable(Guid id, CancellationToken cancellationToken)
    {
        var endpoint = await _endpointService.EnableAsync(id, cancellationToken);
        return Ok(ApiResponse<EndpointDto>.Ok(endpoint, "Monitoring enabled."));
    }

    [HttpPost("{id:guid}/disable")]
    [ProducesResponseType(typeof(ApiResponse<EndpointDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EndpointDto>>> Disable(Guid id, CancellationToken cancellationToken)
    {
        var endpoint = await _endpointService.DisableAsync(id, cancellationToken);
        return Ok(ApiResponse<EndpointDto>.Ok(endpoint, "Monitoring disabled."));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _endpointService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { id }, "Endpoint deleted."));
    }
}
