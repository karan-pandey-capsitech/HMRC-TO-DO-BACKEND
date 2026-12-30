using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Services;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/tasks")]              
[Authorize(Policy = "AuthenticatedUser")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _tasks;

    public TasksController(ITaskService tasks)
    {
        _tasks = tasks;
    }

    [HttpPost]
    public async Task<ActionResult<TaskResponse>> Create(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var response = await _tasks.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Create), new { id = response.Id }, response);
    }

    [HttpGet]
    [OutputCache(PolicyName = "Tasks")]
    public async Task<ActionResult<PagedResponse<TaskResponse>>> GetAll(
        [FromQuery] TaskQueryRequest query,
        CancellationToken cancellationToken)
    {
        return Ok(await _tasks.GetAllAsync(query, cancellationToken));
    }                  

    [HttpGet("{id}")]
    [OutputCache(PolicyName = "Tasks")]
    public async Task<ActionResult<TaskResponse>> GetById(string id, CancellationToken cancellationToken)
    {
        return Ok(await _tasks.GetByIdAsync(id, cancellationToken));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<TaskResponse>> UpdateById(
        string id,
        UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _tasks.UpdateAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteById(string id, CancellationToken cancellationToken)
    {
        await _tasks.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
