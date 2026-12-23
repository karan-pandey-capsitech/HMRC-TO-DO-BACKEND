using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Services;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/tasks/{taskId}/attachments")]
[Authorize(Policy = "AuthenticatedUser")]
public class AttachmentsController : ControllerBase
{
    private readonly IAttachmentService _attachments;

    public AttachmentsController(IAttachmentService attachments)
    {
        _attachments = attachments;
    }

    [HttpPost]
    [RequestSizeLimit(AttachmentService.MaxFileSizeBytes)]
    public async Task<ActionResult<AttachmentResponse>> Upload(
        string taskId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var response = await _attachments.UploadAsync(taskId, file, cancellationToken);
        return CreatedAtAction(nameof(Upload), new { taskId, id = response.Id }, response);
    }

    [HttpGet]
    public async Task<ActionResult<List<AttachmentResponse>>> GetAll(string taskId, CancellationToken cancellationToken)
    {
        return Ok(await _attachments.GetAllAsync(taskId, cancellationToken));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Download(string taskId, string id, CancellationToken cancellationToken)
    {
        var file = await _attachments.GetFileAsync(taskId, id, cancellationToken);
        return PhysicalFile(file.Path, file.ContentType, file.DownloadName);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string taskId, string id, CancellationToken cancellationToken)
    {
        await _attachments.DeleteAsync(taskId, id, cancellationToken);
        return NoContent();
    }
}
