using MongoDB.Driver;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Data;

public class MongoDbContext
{
    public MongoDbContext(IMongoClient client, IConfiguration configuration)
    {
        var databaseName = configuration["Mongo:DatabaseName"];
        var database = client.GetDatabase(databaseName);
        Tasks = database.GetCollection<TaskItem>("tasks");
        Users = database.GetCollection<AppUser>("users");
        RefreshTokens = database.GetCollection<RefreshToken>("refreshTokens");
    }

    public IMongoCollection<TaskItem> Tasks { get; }
    public IMongoCollection<AppUser> Users { get; }
    public IMongoCollection<RefreshToken> RefreshTokens { get; }
}