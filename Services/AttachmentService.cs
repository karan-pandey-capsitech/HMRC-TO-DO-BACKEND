using MongoDB.Bson;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Exceptions;
using TeamTasks.Api.Models;
using TeamTasks.Api.Repositories;

namespace TeamTasks.Api.Services;

public class AttachmentService : IAttachmentService
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;

    private readonly IAttachmentRepository _attachments;
    private readonly ITaskRepository _tasks;
    private readonly ICurrentUserService _currentUser;
    private readonly IWebHostEnvironment _environment;

    public AttachmentService(
        IAttachmentRepository attachments,
        ITaskRepository tasks,
        ICurrentUserService currentUser,
        IWebHostEnvironment environment)
    {
        _attachments = attachments;  
        _tasks = tasks;
        _currentUser = currentUser;
        _environment = environment;
    }

    public async Task<AttachmentResponse> UploadAsync(string taskId, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new ValidationAppException("File is required.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            throw new ValidationAppException("File must be 5 MB or smaller.");
        }

        await GetAccessibleTaskAsync(taskId, cancellationToken);

        var uploadsFolder = GetUploadsFolder();
        Directory.CreateDirectory(uploadsFolder);

        var originalFileName = Path.GetFileName(file.FileName);
        var storedFileName = $"{Guid.NewGuid():N}{Path.GetExtension(originalFileName)}";
        var storedPath = Path.Combine(uploadsFolder, storedFileName);

        await using (var stream = File.Create(storedPath))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var attachment = new Attachment
        {
            Id = ObjectId.GenerateNewId().ToString(),
            TaskId = taskId,
            UploadedByUserId = _currentUser.UserId,
            OriginalFileName = originalFileName,
            StoredFileName = storedFileName,
            ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                ? "application/octet-stream"
                : file.ContentType,
            SizeBytes = file.Length,
            UploadedAt = DateTime.UtcNow
        };

        await _attachments.InsertAsync(attachment, cancellationToken);
        return ToResponse(attachment);
    }

    public async Task<List<AttachmentResponse>> GetAllAsync(string taskId, CancellationToken cancellationToken)
    {
        await GetAccessibleTaskAsync(taskId, cancellationToken);
        var attachments = await _attachments.GetByTaskIdAsync(taskId, cancellationToken);
        return attachments.Select(ToResponse).ToList();
    }

    public async Task<AttachmentFileResult> GetFileAsync(string taskId, string id, CancellationToken cancellationToken)
    {
        await GetAccessibleTaskAsync(taskId, cancellationToken);
        var attachment = await _attachments.GetByIdAsync(taskId, id, cancellationToken);
        if (attachment == null)
        {
            throw new NotFoundAppException("Attachment not found.");
        }

        var storedPath = Path.Combine(GetUploadsFolder(), attachment.StoredFileName);
        if (!File.Exists(storedPath))
        {
            throw new NotFoundAppException("File is missing on disk.");
        }

        return new AttachmentFileResult
        {
            Path = storedPath,
            ContentType = attachment.ContentType,
            DownloadName = attachment.OriginalFileName
        };
    }

    public async Task DeleteAsync(string taskId, string id, CancellationToken cancellationToken)
    {
        await GetAccessibleTaskAsync(taskId, cancellationToken);
        var attachment = await _attachments.GetByIdAsync(taskId, id, cancellationToken);
        if (attachment == null)
        {
            throw new NotFoundAppException("Attachment not found.");
        }

        DeleteStoredFile(attachment.StoredFileName);
        await _attachments.DeleteAsync(id, cancellationToken);
    }

    public async Task DeleteAllForTaskAsync(string taskId, CancellationToken cancellationToken)
    {
        var attachments = await _attachments.GetByTaskIdAsync(taskId, cancellationToken);
        foreach (var attachment in attachments)
        {
            DeleteStoredFile(attachment.StoredFileName);
        }

        await _attachments.DeleteByTaskIdAsync(taskId, cancellationToken);
    }

    private async Task GetAccessibleTaskAsync(string taskId, CancellationToken cancellationToken)
    {
        var task = await _tasks.GetByIdAsync(taskId, cancellationToken);
        if (task == null)
        {
            throw new NotFoundAppException("Task not found.");
        }

        if (!_currentUser.IsAdmin && task.OwnerId != _currentUser.UserId)
        {
            throw new ForbiddenAppException("You cannot access this task.");
        }
    }

    private string GetUploadsFolder()
        => Path.Combine(_environment.ContentRootPath, "uploads");

    private void DeleteStoredFile(string storedFileName)
    {
        var storedPath = Path.Combine(GetUploadsFolder(), storedFileName);
        if (File.Exists(storedPath))
        {
            File.Delete(storedPath);
        }
    }

    private static AttachmentResponse ToResponse(Attachment attachment)
    {
        return new AttachmentResponse
        {
            Id = attachment.Id,
            TaskId = attachment.TaskId,
            UploadedByUserId = attachment.UploadedByUserId,
            OriginalFileName = attachment.OriginalFileName,
            ContentType = attachment.ContentType,
            SizeBytes = attachment.SizeBytes,
            UploadedAt = attachment.UploadedAt
        };
    }
}
