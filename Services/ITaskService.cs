using TeamTasks.Api.Dtos;

namespace TeamTasks.Api.Services;

public interface ITaskService
{
    Task<TaskResponse> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken);
    Task<PagedResponse<TaskResponse>> GetAllAsync(TaskQueryRequest query, CancellationToken cancellationToken);
    Task<TaskResponse> GetByIdAsync(string id, CancellationToken cancellationToken);
    Task<TaskResponse> UpdateAsync(string id, UpdateTaskRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(string id, CancellationToken cancellationToken);
}
