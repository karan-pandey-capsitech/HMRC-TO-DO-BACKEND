using TeamTasks.Api.Models;

namespace TeamTasks.Api.Repositories;

public interface IAttachmentRepository
{
    Task InsertAsync(Attachment attachment, CancellationToken cancellationToken);
    Task<Attachment?> GetByIdAsync(string taskId, string id, CancellationToken cancellationToken);
    Task<List<Attachment>> GetByTaskIdAsync(string taskId, CancellationToken cancellationToken);
    Task DeleteAsync(string id, CancellationToken cancellationToken);
    Task DeleteByTaskIdAsync(string taskId, CancellationToken cancellationToken);
}
