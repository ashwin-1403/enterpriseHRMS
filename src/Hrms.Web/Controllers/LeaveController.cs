using Hrms.Application.Common.Exceptions;
using Hrms.Application.Common.Security;
using Hrms.Application.Features.Leave.Commands;
using Hrms.Application.Features.Leave.Queries;
using Hrms.Domain.Common;
using Hrms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Hrms.Web.Controllers;

/// <summary>Module 2 — Leave Management (self-service application, balances, approval workflow).</summary>
public class LeaveController : AppController
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var balances = await Mediator.Send(new GetLeaveBalancesQuery(), ct);
        var requests = await Mediator.Send(new GetMyLeaveRequestsQuery(), ct);
        return View(new MyLeaveViewModel(balances, requests));
    }

    [HttpGet]
    public async Task<IActionResult> Apply(CancellationToken ct)
    {
        await LoadApplyLookupsAsync(ct);
        var start = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        return View(new ApplyLeaveCommand { StartDate = start, EndDate = start });
    }

    [HttpPost]
    public async Task<IActionResult> Apply(ApplyLeaveCommand command, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await Mediator.Send(command, ct);
                FlashSuccess("Leave request submitted for approval.");
                return RedirectToAction(nameof(Index));
            }
            catch (ValidationException ex) { AddErrors(ex); }
            catch (DomainException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        }

        await LoadApplyLookupsAsync(ct);
        return View(command);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await Mediator.Send(new CancelLeaveCommand(id), ct);
        FlashSuccess("Leave request cancelled.");
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = Policies.ApproveLeave)]
    public async Task<IActionResult> Approvals(CancellationToken ct) =>
        View(await Mediator.Send(new GetPendingApprovalsQuery(), ct));

    [Authorize(Policy = Policies.ApproveLeave)]
    [HttpPost]
    public async Task<IActionResult> Approve(ApproveLeaveCommand command, CancellationToken ct)
    {
        await Mediator.Send(command, ct);
        FlashSuccess("Leave approved and balance updated.");
        return RedirectToAction(nameof(Approvals));
    }

    [Authorize(Policy = Policies.ApproveLeave)]
    [HttpPost]
    public async Task<IActionResult> Reject(RejectLeaveCommand command, CancellationToken ct)
    {
        await Mediator.Send(command, ct);
        FlashSuccess("Leave request rejected.");
        return RedirectToAction(nameof(Approvals));
    }

    private async Task LoadApplyLookupsAsync(CancellationToken ct)
    {
        var balances = await Mediator.Send(new GetLeaveBalancesQuery(), ct);
        ViewData["Balances"] = balances;
        ViewData["LeaveTypes"] = new SelectList(
            balances.Select(b => new { Id = b.LeaveTypeId, Name = $"{b.LeaveTypeName} ({b.Available} available)" }),
            "Id", "Name");
    }
}
