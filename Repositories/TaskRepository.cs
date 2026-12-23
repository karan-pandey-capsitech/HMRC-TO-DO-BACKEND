using MongoDB.Bson;
using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Repositories;

public class TaskRepository : ITaskRepository
{
    private readonly IMongoCollection<TaskItem> _tasks;

    public TaskRepository(MongoDbContext db)
    {
        _tasks = db.Tasks;
    }

    public Task InsertAsync(TaskItem task, CancellationToken cancellationToken)
        => _tasks.InsertOneAsync(task, cancellationToken: cancellationToken);

    public async Task<TaskItem?> GetByIdAsync(string id, CancellationToken cancellationToken)
        => await _tasks.Find(t => t.Id == id).FirstOrDefaultAsync(cancellationToken);

    public async Task<(List<TaskItem> Items, int TotalCount)> QueryAsync(
        TaskQueryRequest query,
        string? ownerId,
        CancellationToken cancellationToken)
    {
        var filter = string.IsNullOrWhiteSpace(ownerId)
            ? Builders<TaskItem>.Filter.Empty
            : Builders<TaskItem>.Filter.Eq(t => t.OwnerId, ownerId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var searchFilter = Builders<TaskItem>.Filter.Regex(
                t => t.Title,
                new BsonRegularExpression(query.Search.Trim(), "i"));
            filter = Builders<TaskItem>.Filter.And(filter, searchFilter);
        }

        if (query.IsCompleted != null)
        {
            var completedFilter = Builders<TaskItem>.Filter.Eq(t => t.IsCompleted, query.IsCompleted.Value);
            filter = Builders<TaskItem>.Filter.And(filter, completedFilter);
        }

        var totalCount = (int)await _tasks.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        var sortBy = (query.SortBy ?? "title").Trim().ToLowerInvariant();
        var descending = string.Equals(query.SortDir, "desc", StringComparison.OrdinalIgnoreCase);

        var sort = sortBy == "iscompleted"
            ? (descending
                ? Builders<TaskItem>.Sort.Descending(t => t.IsCompleted)
                : Builders<TaskItem>.Sort.Ascending(t => t.IsCompleted))
            : (descending
                ? Builders<TaskItem>.Sort.Descending(t => t.Title)
                : Builders<TaskItem>.Sort.Ascending(t => t.Title));

        var items = await _tasks
            .Find(filter)
            .Sort(sort)
            .Skip((query.Page - 1) * query.PageSize)
            .Limit(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task ReplaceAsync(TaskItem task, CancellationToken cancellationToken)
        => _tasks.ReplaceOneAsync(t => t.Id == task.Id, task, cancellationToken: cancellationToken);

    public Task DeleteAsync(string id, CancellationToken cancellationToken)
        => _tasks.DeleteOneAsync(t => t.Id == id, cancellationToken);
}
