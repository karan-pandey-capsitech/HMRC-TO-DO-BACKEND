using TeamTasks.Api.Dtos;

namespace TeamTasks.Api.Services;

public interface IAdminUserService
{
    Task<List<UserResponse>> GetAllAsync(CancellationToken cancellationToken);
}
