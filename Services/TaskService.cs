using System.Text.Json;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Distributed;
using MongoDB.Bson;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Exceptions;
using TeamTasks.Api.Hubs;
using TeamTasks.Api.Models;
using TeamTasks.Api.Repositories;

namespace TeamTasks.Api.Services;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _tasks;
    private readonly IAttachmentService _attachments;
    private readonly ICurrentUserService _currentUser;
    private readonly IDistributedCache _cache;
    private readonly IOutputCacheStore _outputCache;
    private readonly IHubContext<NotificationHub> _hub;

    public TaskService(
        ITaskRepository tasks,
        IAttachmentService attachments,
        ICurrentUserService currentUser,
        IDistributedCache cache,
        IOutputCacheStore outputCache,
        IHubContext<NotificationHub> hub)
    {
        _tasks = tasks;
        _attachments = attachments;
        _currentUser = currentUser;
        _cache = cache;
        _outputCache = outputCache;
        _hub = hub;
    }

    public async Task<TaskResponse> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ValidationAppException("Title is required.");
        }

        var task = new TaskItem
        {
            Id = ObjectId.GenerateNewId().ToString(),
            Title = request.Title.Trim(),
            OwnerId = _currentUser.UserId,
            IsCompleted = false
        };

        await _tasks.InsertAsync(task, cancellationToken);
        await _outputCache.EvictByTagAsync("tasks", cancellationToken);
        await _hub.Clients.All.SendAsync("TaskCreated", task.Id, task.Title, cancellationToken);
        return ToResponse(task);
    }

    public async Task<PagedResponse<TaskResponse>> GetAllAsync(TaskQueryRequest query, CancellationToken cancellationToken)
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

        var ownerId = _currentUser.IsAdmin ? null : _currentUser.UserId;
        var (tasks, totalCount) = await _tasks.QueryAsync(query, ownerId, cancellationToken);
        var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);

        return new PagedResponse<TaskResponse>
        {
            Items = tasks.Select(ToResponse).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }

    public async Task<TaskResponse> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        var cacheKey = $"task:{id}";
        var cachedJson = await _cache.GetStringAsync(cacheKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(cachedJson))
        {
            var cached = JsonSerializer.Deserialize<TaskResponse>(cachedJson);
            if (cached is not null)
            {
                EnsureCanAccess(cached.OwnerId);
                return cached;
            }
        }

        var task = await _tasks.GetByIdAsync(id, cancellationToken);
        if (task == null)
        {
            throw new NotFoundAppException("Task not found.");
        }

        EnsureCanAccess(task.OwnerId);
        var response = ToResponse(task);
        await _cache.SetStringAsync(
            cacheKey,
            JsonSerializer.Serialize(response),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
            },
            cancellationToken);

        return response;
    }

    public async Task<TaskResponse> UpdateAsync(string id, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ValidationAppException("Title is required.");
        }

        var task = await GetAccessibleTaskAsync(id, cancellationToken);
        task.Title = request.Title.Trim();
        task.IsCompleted = request.IsCompleted;
        await _tasks.ReplaceAsync(task, cancellationToken);
        await _cache.RemoveAsync($"task:{id}", cancellationToken);
        await _outputCache.EvictByTagAsync("tasks", cancellationToken);
        await _hub.Clients.All.SendAsync("TaskUpdated", task.Id, task.Title, cancellationToken);
        return ToResponse(task);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken)
    {
        await GetAccessibleTaskAsync(id, cancellationToken);
        await _attachments.DeleteAllForTaskAsync(id, cancellationToken);
        await _tasks.DeleteAsync(id, cancellationToken);
        await _cache.RemoveAsync($"task:{id}", cancellationToken);
        await _outputCache.EvictByTagAsync("tasks", cancellationToken);
        await _hub.Clients.All.SendAsync("TaskDeleted", id, cancellationToken);
    }

    private async Task<TaskItem> GetAccessibleTaskAsync(string id, CancellationToken cancellationToken)
    {
        var task = await _tasks.GetByIdAsync(id, cancellationToken);
        if (task == null)
        {
            throw new NotFoundAppException("Task not found.");
        }

        EnsureCanAccess(task.OwnerId);
        return task;
    }

    private void EnsureCanAccess(string ownerId)
    {
        if (!_currentUser.IsAdmin && ownerId != _currentUser.UserId)
        {
            throw new ForbiddenAppException("You cannot access this task.");
        }
    }

    private static TaskResponse ToResponse(TaskItem task)
    {
        return new TaskResponse
        {
            Id = task.Id,
            Title = task.Title,
            OwnerId = task.OwnerId,
            IsCompleted = task.IsCompleted
        };
    }
}
