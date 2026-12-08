using Hrms.Application.Common.Models;
using Hrms.Application.Common.Security;
using Hrms.Application.Features.Employees;
using Hrms.Application.Features.Employees.Commands;
using Hrms.Application.Features.Employees.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hrms.Web.Controllers.Api;

[ApiController]
[Route("api/v1/employees")]
[Produces("application/json")]
public class EmployeesApiController(ISender mediator) : ControllerBase
{
    /// <summary>Search the employee directory.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<EmployeeListItemDto>>(StatusCodes.Status200OK)]
    public Task<PagedResult<EmployeeListItemDto>> GetAll([FromQuery] GetEmployeesQuery query, CancellationToken ct) =>
        mediator.Send(query, ct);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<EmployeeDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<EmployeeDetailsDto> Get(Guid id, CancellationToken ct) =>
        mediator.Send(new GetEmployeeByIdQuery(id), ct);

    [HttpPost]
    [Authorize(Policy = Policies.ManageEmployees)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateEmployeeCommand command, CancellationToken ct)
    {
        var id = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id }, new { id });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.ManageEmployees)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateEmployeeCommand command, CancellationToken ct)
    {
        command.Id = id;
        await mediator.Send(command, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = Policies.ManageEmployees)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, [FromBody] DeactivateEmployeeCommand command, CancellationToken ct)
    {
        command.Id = id;
        await mediator.Send(command, ct);
        return NoContent();
    }
}
