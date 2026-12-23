using TeamTasks.Api.Dtos;

namespace TeamTasks.Api.Services;

public interface IAttachmentService
{
    Task<AttachmentResponse> UploadAsync(string taskId, IFormFile file, CancellationToken cancellationToken);
    Task<List<AttachmentResponse>> GetAllAsync(string taskId, CancellationToken cancellationToken);
    Task<AttachmentFileResult> GetFileAsync(string taskId, string id, CancellationToken cancellationToken);
    Task DeleteAsync(string taskId, string id, CancellationToken cancellationToken);
    Task DeleteAllForTaskAsync(string taskId, CancellationToken cancellationToken);
}

public sealed class AttachmentFileResult
{
    public string Path { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public string DownloadName { get; init; } = string.Empty;
}
