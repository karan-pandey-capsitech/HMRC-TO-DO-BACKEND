using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/dev/emails")]
[AllowAnonymous]
public class DevEmailsController : ControllerBase
{
    private readonly ILogger<DevEmailsController> _logger;

    public DevEmailsController(ILogger<DevEmailsController> logger)
    {
        _logger = logger;
    }

    [HttpPost]
    public IActionResult Receive(DevEmailRequest request)
    {
        _logger.LogInformation(
            "Fake inbox received email to {To}. Subject: {Subject}. Body: {Body}",
            request.To,
            request.Subject,`
            request.Body);

        return Ok(new { message = "Fake email accepted." });
    }
}

public class DevEmailRequest
{
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}