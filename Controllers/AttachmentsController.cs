using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Security.Claims;
using TeamTasks.Api.Data;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/tasks/{taskId}/attachments")]
[Authorize(Policy = "AuthenticatedUser")]
public class AttachmentsController : ControllerBase
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;

    private readonly MongoDbContext _db;
    private readonly IWebHostEnvironment _environment;

    public AttachmentsController(MongoDbContext db, IWebHostEnvironment environment)
    {
        _db = db;
        _environment = environment;
    }

    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("User id is missing from the token.");
    }

    private bool IsAdmin()
    {
        return User.IsInRole("Admin");
    }

    private bool CanAccess(TaskItem task)
    {
        return IsAdmin() || task.OwnerId == GetUserId();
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

    [HttpPost]
    [RequestSizeLimit(MaxFileSizeBytes)]
    public async Task<ActionResult<AttachmentResponse>> Upload(
        string taskId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new ApiErrorResponse { Message = "File is required." });
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return BadRequest(new ApiErrorResponse { Message = "File must be 5 MB or smaller." });
        }

        var task = await _db.Tasks
            .Find(t => t.Id == taskId)
            .FirstOrDefaultAsync(cancellationToken);

        if (task == null)
        {
            return NotFound(new ApiErrorResponse { Message = "Task not found." });
        }

        if (!CanAccess(task))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse { Message = "You cannot access this task." });
        }

        var uploadsFolder = Path.Combine(_environment.ContentRootPath, "uploads");
        Directory.CreateDirectory(uploadsFolder);

        var originalFileName = Path.GetFileName(file.FileName);
        var storedFileName = $"{Guid.NewGuid():N}{Path.GetExtension(originalFileName)}";
        var storedPath = Path.Combine(uploadsFolder, storedFileName);

        await using (var stream = System.IO.File.Create(storedPath))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var attachment = new Attachment
        {
            Id = ObjectId.GenerateNewId().ToString(),
            TaskId = task.Id,
            UploadedByUserId = GetUserId(),
            OriginalFileName = originalFileName,
            StoredFileName = storedFileName,
            ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                ? "application/octet-stream"
                : file.ContentType,
            SizeBytes = file.Length,
            UploadedAt = DateTime.UtcNow
        };

        await _db.Attachments.InsertOneAsync(attachment, cancellationToken: cancellationToken);

        return CreatedAtAction(
            nameof(Upload),
            new { taskId, id = attachment.Id },
            ToResponse(attachment));
    } 

        [HttpGet("{id}")]
    public async Task<IActionResult> Download(
        string taskId,
        string id,
        CancellationToken cancellationToken)
    {
        var task = await _db.Tasks
            .Find(t => t.Id == taskId)
            .FirstOrDefaultAsync(cancellationToken);

        if (task == null)
        {
            return NotFound(new ApiErrorResponse { Message = "Task not found." });
        }

        if (!CanAccess(task))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse { Message = "You cannot access this task." });
        }

        var attachment = await _db.Attachments
            .Find(a => a.Id == id && a.TaskId == taskId)
            .FirstOrDefaultAsync(cancellationToken);

        if (attachment == null)
        {
            return NotFound(new ApiErrorResponse { Message = "Attachment not found." });
        }

        var storedPath = Path.Combine(_environment.ContentRootPath, "uploads", attachment.StoredFileName);

        if (!System.IO.File.Exists(storedPath))
        {
            return NotFound(new ApiErrorResponse { Message = "File is missing on disk." });
        }

        return PhysicalFile(storedPath, attachment.ContentType, attachment.OriginalFileName);
    }

        [HttpGet]
    public async Task<ActionResult<List<AttachmentResponse>>> GetAll(
        string taskId,
        CancellationToken cancellationToken)
    {
        var task = await _db.Tasks
            .Find(t => t.Id == taskId)
            .FirstOrDefaultAsync(cancellationToken);

        if (task == null)
        {
            return NotFound(new ApiErrorResponse { Message = "Task not found." });
        }

        if (!CanAccess(task))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse { Message = "You cannot access this task." });
        }

        var attachments = await _db.Attachments
            .Find(a => a.TaskId == taskId)
            .ToListAsync(cancellationToken);

        var response = attachments.Select(ToResponse).ToList();
        return Ok(response);
    }

        [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(
        string taskId,
        string id,
        CancellationToken cancellationToken)
    {
        var task = await _db.Tasks
            .Find(t => t.Id == taskId)
            .FirstOrDefaultAsync(cancellationToken);

        if (task == null)
        {
            return NotFound(new ApiErrorResponse { Message = "Task not found." });
        }

        if (!CanAccess(task))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse { Message = "You cannot access this task." });
        }

        var attachment = await _db.Attachments
            .Find(a => a.Id == id && a.TaskId == taskId)
            .FirstOrDefaultAsync(cancellationToken);

        if (attachment == null)
        {
            return NotFound(new ApiErrorResponse { Message = "Attachment not found." });
        }

        var storedPath = Path.Combine(_environment.ContentRootPath, "uploads", attachment.StoredFileName);

        if (System.IO.File.Exists(storedPath))
        {
            System.IO.File.Delete(storedPath);
        }

        await _db.Attachments.DeleteOneAsync(a => a.Id == id, cancellationToken);

        return NoContent();
    }
}