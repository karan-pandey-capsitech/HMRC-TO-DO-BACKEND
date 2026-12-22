using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TeamTasks.Api.Models;

public class RevokedAccessToken
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    public string Jti { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime RevokedAt { get; set; } = DateTime.UtcNow;
}
