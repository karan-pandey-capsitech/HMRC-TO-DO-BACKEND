using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/tasks")]
public class TasksController : ControllerBase
{
    private readonly MongoDbContext _db;

    public TasksController(MongoDbContext db)
    {
        _db = db;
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
            OwnerId = "000000000000000000000001",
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
        var tasks = await _db.Tasks
            .Find(_ => true)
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
    public async Task<ActionResult<TaskResponse>> UpdateById(string id, UpdateTaskRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest("Title is required.");
        }

        var task = await _db.Tasks.Find(t => t.Id == id).FirstOrDefaultAsync();
        if (task == null)
        {
            return NotFound("Task not found.");
        }
        task.Title = request.Title.Trim();
        await _db.Tasks.ReplaceOneAsync(t => t.Id == id, task);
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
    public async Task<ActionResult<TaskResponse>> DeleteById(string id)
    {
      

        var result = await _db.Tasks.DeleteOneAsync(t => t.Id == id);
        if (result.DeletedCount == 0)
        {
            return NotFound();
        }
        return NoContent();
        
    }

}