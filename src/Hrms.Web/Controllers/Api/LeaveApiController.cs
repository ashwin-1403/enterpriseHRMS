using Hrms.Application.Common.Security;
using Hrms.Application.Features.Leave;
using Hrms.Application.Features.Leave.Commands;
using Hrms.Application.Features.Leave.Queries;
using Hrms.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hrms.Web.Controllers.Api;

[ApiController]
[Route("api/v1/leave")]
[Produces("application/json")]
public class LeaveApiController(ISender mediator) : ControllerBase
{
    [HttpGet("types")]
    public Task<IReadOnlyList<LeaveTypeDto>> GetTypes(CancellationToken ct) =>
        mediator.Send(new GetLeaveTypesQuery(), ct);

    /// <summary>Balances for the signed-in employee, or for <paramref name="employeeId"/> (HR / manager only).</summary>
    [HttpGet("balances")]
    public Task<IReadOnlyList<LeaveBalanceDto>> GetBalances([FromQuery] Guid? employeeId, [FromQuery] int? year, CancellationToken ct) =>
        mediator.Send(new GetLeaveBalancesQuery(employeeId, year), ct);

    [HttpGet("requests/mine")]
    public Task<IReadOnlyList<LeaveRequestDto>> GetMine([FromQuery] LeaveStatus? status, CancellationToken ct) =>
        mediator.Send(new GetMyLeaveRequestsQuery(status), ct);

    [HttpPost("requests")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Apply(ApplyLeaveCommand command, CancellationToken ct)
    {
        var id = await mediator.Send(command, ct);
        return Created($"/api/v1/leave/requests/{id}", new { id });
    }

    [HttpPost("requests/{id:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await mediator.Send(new CancelLeaveCommand(id), ct);
        return NoContent();
    }

    [HttpGet("approvals")]
    [Authorize(Policy = Policies.ApproveLeave)]
    public Task<IReadOnlyList<LeaveRequestDto>> GetPendingApprovals(CancellationToken ct) =>
        mediator.Send(new GetPendingApprovalsQuery(), ct);

    [HttpPost("requests/{id:guid}/approve")]
    [Authorize(Policy = Policies.ApproveLeave)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Approve(Guid id, [FromBody] ApproveLeaveCommand command, CancellationToken ct)
    {
        command.Id = id;
        await mediator.Send(command, ct);
        return NoContent();
    }

    [HttpPost("requests/{id:guid}/reject")]
    [Authorize(Policy = Policies.ApproveLeave)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reject(Guid id, [FromBody] RejectLeaveCommand command, CancellationToken ct)
    {
        command.Id = id;
        await mediator.Send(command, ct);
        return NoContent();
    }
}
