using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize(Policy = "AuthenticatedUser")]
public class TasksController : ControllerBase


{
    private readonly MongoDbContext _db;

    public TasksController(MongoDbContext db)
    {
        _db = db;
    }


    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("User id is missing from the token.");
    }

    private bool IsAdmin()
    {
        return User.IsInRole("Admin");
    }

    private bool CanAccess(TaskItem task)
    {
        return IsAdmin() || task.OwnerId == GetUserId();     
    }


    [HttpPost]
    public async Task<ActionResult<TaskResponse>> Create(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest("Title is required.");
        } 
          var task = new TaskItem
        {
            Id = ObjectId.GenerateNewId().ToString(),
            Title = request.Title.Trim(),
            OwnerId = GetUserId(),
            IsCompleted = false
        };
        await _db.Tasks.InsertOneAsync(task, cancellationToken: cancellationToken);
        
        var response = new TaskResponse
        {
            Id = task.Id,
            Title = task.Title,
            OwnerId = task.OwnerId,
            IsCompleted = task.IsCompleted
        };

        return CreatedAtAction(nameof(Create), new { id = task.Id }, response);
    }

   [HttpGet]
    public async Task<ActionResult<List<TaskResponse>>> GetAll(CancellationToken cancellationToken)
    {
         
          var filter = IsAdmin()
            ? Builders<TaskItem>.Filter.Empty
            : Builders<TaskItem>.Filter.Eq(t => t.OwnerId, GetUserId());

            var tasks = await _db.Tasks
            .Find(filter)
            .ToListAsync(cancellationToken);

        var response = tasks.Select(task => new TaskResponse
        {
            Id = task.Id,
            Title = task.Title,
            OwnerId = task.OwnerId,
            IsCompleted = task.IsCompleted
        }).ToList();

        return Ok(response);
    }

         [HttpGet("{id}")]
    public async Task<ActionResult<TaskResponse>> GetById(string id, CancellationToken cancellationToken)
    {
        var task = await _db.Tasks
            .Find(t => t.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        if (task == null)
        {
            return NotFound("Task not found.");
        }

        if (!CanAccess(task))
        {
            return Forbid();
        }

        var response = new TaskResponse
        {
            Id = task.Id,
            Title = task.Title,
            OwnerId = task.OwnerId,
            IsCompleted = task.IsCompleted
        };

        return Ok(response);
    }

     [HttpPut("{id}")]
    public async Task<ActionResult<TaskResponse>> UpdateById(
        string id,
        UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest("Title is required.");
        }

        var task = await _db.Tasks
            .Find(t => t.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        if (task == null)
        {
            return NotFound("Task not found.");
        }

        if (!CanAccess(task))
        {
            return Forbid();
        }

        task.Title = request.Title.Trim();
        task.IsCompleted = request.IsCompleted;

        await _db.Tasks.ReplaceOneAsync(
            t => t.Id == id,
            task,
            cancellationToken: cancellationToken);

        var response = new TaskResponse
        {
            Id = task.Id,
            Title = task.Title,
            OwnerId = task.OwnerId,
            IsCompleted = task.IsCompleted
        };

        return Ok(response);
    }

       [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteById(string id, CancellationToken cancellationToken)
    {
        var task = await _db.Tasks
            .Find(t => t.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        if (task == null)
        {
            return NotFound("Task not found.");
        }

        if (!CanAccess(task))
        {
            return Forbid();
        }

        await _db.Tasks.DeleteOneAsync(t => t.Id == id, cancellationToken);
        return NoContent();
    }

}