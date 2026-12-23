using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.AspNetCore.SignalR;
using TeamTasks.Api.Hubs;
using Microsoft.AspNetCore.OutputCaching;
using System.Text.Json;
namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize(Policy = "AuthenticatedUser")]
public class TasksController : ControllerBase


{
private readonly MongoDbContext _db;
private readonly IDistributedCache _distributedCache;
private readonly IWebHostEnvironment _environment;
private readonly IHubContext<NotificationHub> _hub;
private readonly IOutputCacheStore _outputCache;

public TasksController(
    MongoDbContext db,
    IDistributedCache distributedCache,
    IWebHostEnvironment environment,
    IHubContext<NotificationHub> hub,
    IOutputCacheStore outputCache)
{
    _db = db;
    _distributedCache = distributedCache;
    _environment = environment;
    _hub = hub;
    _outputCache = outputCache;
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
            return BadRequest(new ApiErrorResponse { Message = "Title is required." });
        } 
          var task = new TaskItem
        {
            Id = ObjectId.GenerateNewId().ToString(),
            Title = request.Title.Trim(),
            OwnerId = GetUserId(),
            IsCompleted = false
        };
        await _db.Tasks.InsertOneAsync(task, cancellationToken: cancellationToken);
        await _outputCache.EvictByTagAsync("tasks", cancellationToken);
        await _hub.Clients.All.SendAsync("TaskCreated", task.Id, task.Title, cancellationToken);     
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
 [OutputCache(PolicyName = "Tasks")]
public async Task<ActionResult<PagedResponse<TaskResponse>>> GetAll(
    [FromQuery] TaskQueryRequest query,
    CancellationToken cancellationToken)
{
    if (query.Page < 1)
    {
        query.Page = 1;
    }

    if (query.PageSize < 1)
    {
        query.PageSize = 10;
    }

    if (query.PageSize > 50)
    {
        query.PageSize = 50;
    }

     var filter = IsAdmin()
        ? Builders<TaskItem>.Filter.Empty
        : Builders<TaskItem>.Filter.Eq(t => t.OwnerId, GetUserId());

    if (!string.IsNullOrWhiteSpace(query.Search))
    {
        var searchFilter = Builders<TaskItem>.Filter.Regex(
            t => t.Title,
            new MongoDB.Bson.BsonRegularExpression(query.Search.Trim(), "i"));

        filter = Builders<TaskItem>.Filter.And(filter, searchFilter);
    }

    if (query.IsCompleted != null)
    {
        var completedFilter = Builders<TaskItem>.Filter.Eq(t => t.IsCompleted, query.IsCompleted.Value);
        filter = Builders<TaskItem>.Filter.And(filter, completedFilter);
    }

    var totalCount = (int)await _db.Tasks.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
    var sortBy = (query.SortBy ?? "title").Trim().ToLowerInvariant();
    var descending = string.Equals(query.SortDir, "desc", StringComparison.OrdinalIgnoreCase);

    var sort = sortBy == "iscompleted"
        ? (descending
            ? Builders<TaskItem>.Sort.Descending(t => t.IsCompleted)
            : Builders<TaskItem>.Sort.Ascending(t => t.IsCompleted))
        : (descending
            ? Builders<TaskItem>.Sort.Descending(t => t.Title)
            : Builders<TaskItem>.Sort.Ascending(t => t.Title));
    var tasks = await _db.Tasks
        .Find(filter)
        .Sort(sort)
        .Skip((query.Page - 1) * query.PageSize)
        .Limit(query.PageSize)
        .ToListAsync(cancellationToken);

    var items = tasks.Select(task => new TaskResponse
    {
        Id = task.Id,
        Title = task.Title,
        OwnerId = task.OwnerId,
        IsCompleted = task.IsCompleted
    }).ToList();

    var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);

    var response = new PagedResponse<TaskResponse>
    {
        Items = items,
        Page = query.Page,
        PageSize = query.PageSize,
        TotalCount = totalCount,
        TotalPages = totalPages
    };

    return Ok(response);
}

 [HttpGet("{id}")]
[OutputCache(PolicyName = "Tasks")]
public async Task<ActionResult<TaskResponse>> GetById(string id, CancellationToken cancellationToken)
{
    var cacheKey = $"task:{id}";
    var cachedJson = await _distributedCache.GetStringAsync(cacheKey, cancellationToken);

    if (!string.IsNullOrWhiteSpace(cachedJson))
    {
        var cachedResponse = JsonSerializer.Deserialize<TaskResponse>(cachedJson);
        if (cachedResponse is not null)
        {
            if (!IsAdmin() && cachedResponse.OwnerId != GetUserId())
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse { Message = "You cannot access this task." });
            }

            return Ok(cachedResponse);
        }
    }

    var task = await _db.Tasks
        .Find(t => t.Id == id)
        .FirstOrDefaultAsync(cancellationToken);

    if (task == null)
    {
        return NotFound(new ApiErrorResponse { Message = "Task not found." });
    }

    if (!CanAccess(task))
    {
        return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse { Message = "You cannot access this task." });
    }

    var response = new TaskResponse
    {
        Id = task.Id,
        Title = task.Title,
        OwnerId = task.OwnerId,
        IsCompleted = task.IsCompleted
    };

    await _distributedCache.SetStringAsync(
        cacheKey,
        JsonSerializer.Serialize(response),
        new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
        },
        cancellationToken);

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
            return BadRequest(new ApiErrorResponse { Message = "Title is required." });
        }

        var task = await _db.Tasks
            .Find(t => t.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        if (task == null)
        {
            return NotFound(new ApiErrorResponse { Message = "Task not found." });
        }

        if (!CanAccess(task))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse { Message = "You cannot access this task." });
        }

        task.Title = request.Title.Trim();
        task.IsCompleted = request.IsCompleted;

        await _db.Tasks.ReplaceOneAsync(
            t => t.Id == id,
            task,
            cancellationToken: cancellationToken);
           await _distributedCache.RemoveAsync($"task:{id}", cancellationToken);
           await _outputCache.EvictByTagAsync("tasks", cancellationToken);
           await _hub.Clients.All.SendAsync("TaskUpdated", task.Id, task.Title, cancellationToken);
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
            return NotFound(new ApiErrorResponse { Message = "Task not found." });
        }

        if (!CanAccess(task))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse { Message = "You cannot access this task." });
        }

           var attachments = await _db.Attachments
            .Find(a => a.TaskId == id)
            .ToListAsync(cancellationToken);

        var uploadsFolder = Path.Combine(_environment.ContentRootPath, "uploads");

        foreach (var attachment in attachments)
        {
            var storedPath = Path.Combine(uploadsFolder, attachment.StoredFileName);
            if (System.IO.File.Exists(storedPath))
            {
                System.IO.File.Delete(storedPath);
            }
        }

        await _db.Attachments.DeleteManyAsync(a => a.TaskId == id, cancellationToken);
        await _db.Tasks.DeleteOneAsync(t => t.Id == id, cancellationToken);
        await _distributedCache.RemoveAsync($"task:{id}", cancellationToken);
        await _outputCache.EvictByTagAsync("tasks", cancellationToken);
        await _hub.Clients.All.SendAsync("TaskDeleted", id, cancellationToken);
        return NoContent();
    }

}