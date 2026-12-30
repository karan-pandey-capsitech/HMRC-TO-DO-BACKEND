using TeamTasks.Api.Dtos;
using TeamTasks.Api.Repositories;

namespace TeamTasks.Api.Services;

public class AdminUserService : IAdminUserService
{
    private readonly IUserRepository _users;

    public AdminUserService(IUserRepository users)
    {
        _users = users;
    }

    public async Task<List<UserResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var users = await _users.GetAllAsync(cancellationToken);
        return users.Select(user => new UserResponse
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            Role = user.Role,
            CreatedAt = user.CreatedAt
        }).ToList();
    }
}
                                                             