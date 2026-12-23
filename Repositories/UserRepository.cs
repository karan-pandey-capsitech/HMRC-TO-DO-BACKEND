using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Repositories;

public class UserRepository : IUserRepository
{
    private readonly IMongoCollection<AppUser> _users;

    public UserRepository(MongoDbContext db)
    {
        _users = db.Users;
    }

    public Task<List<AppUser>> GetAllAsync(CancellationToken cancellationToken)
        => _users.Find(_ => true).ToListAsync(cancellationToken);
}
