using TeamTasks.Api.Dtos;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Repositories;

public interface ITaskRepository
{
    Task InsertAsync(TaskItem task, CancellationToken cancellationToken);
    Task<TaskItem?> GetByIdAsync(string id, CancellationToken cancellationToken);
    Task<(List<TaskItem> Items, int TotalCount)> QueryAsync(
        TaskQueryRequest query,
        string? ownerId,
        CancellationToken cancellationToken);
    Task ReplaceAsync(TaskItem task, CancellationToken cancellationToken);
    Task DeleteAsync(string id, CancellationToken cancellationToken);
}
