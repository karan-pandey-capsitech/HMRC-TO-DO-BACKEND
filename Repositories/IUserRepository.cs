using TeamTasks.Api.Models;

namespace TeamTasks.Api.Repositories;

public interface IUserRepository
{
    Task<List<AppUser>> GetAllAsync(CancellationToken cancellationToken);
}
