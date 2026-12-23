using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Repositories;

public class AttachmentRepository : IAttachmentRepository
{
    private readonly IMongoCollection<Attachment> _attachments;

    public AttachmentRepository(MongoDbContext db)
    {
        _attachments = db.Attachments;
    }

    public Task InsertAsync(Attachment attachment, CancellationToken cancellationToken)
        => _attachments.InsertOneAsync(attachment, cancellationToken: cancellationToken);

    public async Task<Attachment?> GetByIdAsync(string taskId, string id, CancellationToken cancellationToken)
        => await _attachments.Find(a => a.Id == id && a.TaskId == taskId).FirstOrDefaultAsync(cancellationToken);

    public Task<List<Attachment>> GetByTaskIdAsync(string taskId, CancellationToken cancellationToken)
        => _attachments.Find(a => a.TaskId == taskId).ToListAsync(cancellationToken);

    public Task DeleteAsync(string id, CancellationToken cancellationToken)
        => _attachments.DeleteOneAsync(a => a.Id == id, cancellationToken);

    public Task DeleteByTaskIdAsync(string taskId, CancellationToken cancellationToken)
        => _attachments.DeleteManyAsync(a => a.TaskId == taskId, cancellationToken);
}
