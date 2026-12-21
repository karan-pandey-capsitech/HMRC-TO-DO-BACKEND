using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace TeamTasks.Api.Models;

public class TaskItem
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.ObjectId)]
    public string OwnerId { get; set; } = string.Empty;

    public bool IsCompleted { get; set; }
}