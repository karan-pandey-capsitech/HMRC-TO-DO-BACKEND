using Microsoft.Extensions.Options;
using MongoDB.Driver;
using TeamTasks.Api.Models;
using TeamTasks.Api.Options;

namespace TeamTasks.Api.Data;

public class MongoDbContext
{
    public MongoDbContext(IMongoClient client, IOptions<MongoOptions> mongoOptions)
    {
        var database = client.GetDatabase(mongoOptions.Value.DatabaseName);
        Tasks = database.GetCollection<TaskItem>("tasks");
        Users = database.GetCollection<AppUser>("users");
        Roles = database.GetCollection<AppRole>("roles");
        RefreshTokens = database.GetCollection<RefreshToken>("refreshTokens");
        Attachments = database.GetCollection<Attachment>("attachments");
        RevokedAccessTokens = database.GetCollection<RevokedAccessToken>("revokedAccessTokens");
    }

    public IMongoCollection<TaskItem> Tasks { get; }
    public IMongoCollection<AppUser> Users { get; }
    public IMongoCollection<AppRole> Roles { get; }
    public IMongoCollection<RefreshToken> RefreshTokens { get; }
    public IMongoCollection<Attachment> Attachments { get; }
    public IMongoCollection<RevokedAccessToken> RevokedAccessTokens { get; }
}