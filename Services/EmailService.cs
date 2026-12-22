using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using TeamTasks.Api.Options;

namespace TeamTasks.Api.Services;

public class EmailService
{
    private readonly ILogger<EmailService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly EmailOptions _emailOptions;

    public EmailService(
        ILogger<EmailService> logger,
        IHttpClientFactory httpClientFactory,
        IOptions<EmailOptions> emailOptions)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _emailOptions = emailOptions.Value;
    }

    public async Task SendWelcomeEmailAsync(string toEmail, CancellationToken cancellationToken)
    {
        const string subject = "Welcome to TeamTasks";
        const string body = "Your account is ready.";

        if (string.IsNullOrWhiteSpace(_emailOptions.ApiUrl))
        {
            _logger.LogInformation(
                "Welcome email to {Email}. Subject: {Subject}. Body: {Body}",
                toEmail,
                subject,
                body);
            return;
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            var payload = new
            {
                from = _emailOptions.From,
                to = toEmail,
                subject,
                body
            };

            var response = await client.PostAsJsonAsync(_emailOptions.ApiUrl, payload, cancellationToken);
            response.EnsureSuccessStatusCode();

            _logger.LogInformation("Welcome email sent to {Email} using HttpClient.", toEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send welcome email to {Email}.", toEmail);
        }
    }
}