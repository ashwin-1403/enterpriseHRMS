using Hrms.Application.Common.Exceptions;
using Hrms.Application.Common.Security;
using Hrms.Application.Features.Employees.Commands;
using Hrms.Application.Features.Employees.Queries;
using Hrms.Application.Features.Leave;
using Hrms.Application.Features.Leave.Queries;
using Hrms.Domain.Common;
using Hrms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Hrms.Web.Controllers;

/// <summary>Module 1 — Employee Management (directory, onboarding, profile maintenance, off-boarding).</summary>
public class EmployeesController : AppController
{
    public async Task<IActionResult> Index([FromQuery] GetEmployeesQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        var departments = await Mediator.Send(new GetDepartmentLookupQuery(), ct);
        return View(new EmployeeIndexViewModel(query, result, new SelectList(departments, "Id", "Name", query.DepartmentId)));
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var employee = await Mediator.Send(new GetEmployeeByIdQuery(id), ct);

        IReadOnlyList<LeaveBalanceDto>? balances = null;
        try
        {
            balances = await Mediator.Send(new GetLeaveBalancesQuery(id), ct);
        }
        catch (ForbiddenAccessException)
        {
            // Viewer is not HR / the manager: balances are simply hidden.
        }

        return View(new EmployeeDetailsViewModel(employee, balances));
    }

    [Authorize(Policy = Policies.ManageEmployees)]
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        await LoadLookupsAsync(null, ct);
        return View(new CreateEmployeeCommand { DateOfJoining = DateOnly.FromDateTime(DateTime.Today) });
    }

    [Authorize(Policy = Policies.ManageEmployees)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeCommand command, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var id = await Mediator.Send(command, ct);
                FlashSuccess($"{command.FirstName} {command.LastName} has been onboarded and leave balances allocated.");
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (ValidationException ex) { AddErrors(ex); }
            catch (DomainException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        }

        await LoadLookupsAsync(null, ct);
        return View(command);
    }

    [Authorize(Policy = Policies.ManageEmployees)]
    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var e = await Mediator.Send(new GetEmployeeByIdQuery(id), ct);
        await LoadLookupsAsync(id, ct);
        ViewData["EmployeeCode"] = e.EmployeeCode;
        return View(new UpdateEmployeeCommand
        {
            Id = e.Id,
            FirstName = e.FirstName,
            LastName = e.LastName,
            Email = e.Email,
            Phone = e.Phone,
            DateOfBirth = e.DateOfBirth,
            Gender = e.Gender,
            DepartmentId = e.DepartmentId,
            Designation = e.Designation,
            EmploymentType = e.EmploymentType,
            ManagerId = e.ManagerId,
            Status = e.Status
        });
    }

    [Authorize(Policy = Policies.ManageEmployees)]
    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, UpdateEmployeeCommand command, CancellationToken ct)
    {
        command.Id = id;
        if (ModelState.IsValid)
        {
            try
            {
                await Mediator.Send(command, ct);
                FlashSuccess("Employee profile updated.");
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (ValidationException ex) { AddErrors(ex); }
            catch (DomainException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        }

        await LoadLookupsAsync(id, ct);
        return View(command);
    }

    [Authorize(Policy = Policies.ManageEmployees)]
    [HttpPost]
    public async Task<IActionResult> Deactivate(DeactivateEmployeeCommand command, CancellationToken ct)
    {
        await Mediator.Send(command, ct); // DomainException → flash message via MvcExceptionFilter
        FlashSuccess("Employee has been deactivated and pending leave requests withdrawn.");
        return RedirectToAction(nameof(Details), new { id = command.Id });
    }

    private async Task LoadLookupsAsync(Guid? employeeId, CancellationToken ct)
    {
        ViewData["Departments"] = new SelectList(await Mediator.Send(new GetDepartmentLookupQuery(), ct), "Id", "Name");
        ViewData["Managers"] = new SelectList(await Mediator.Send(new GetManagerLookupQuery(employeeId), ct), "Id", "Name");
    }
}
