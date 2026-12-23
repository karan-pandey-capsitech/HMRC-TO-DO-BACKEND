using TeamTasks.Api.Repositories;

namespace TeamTasks.Api.Services;

public class RefreshTokenCleanupService : BackgroundService
{
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IRevokedAccessTokenRepository _revokedAccessTokens;
    private readonly ILogger<RefreshTokenCleanupService> _logger;

    public RefreshTokenCleanupService(
        IRefreshTokenRepository refreshTokens,
        IRevokedAccessTokenRepository revokedAccessTokens,
        ILogger<RefreshTokenCleanupService> logger)
    {
        _refreshTokens = refreshTokens;
        _revokedAccessTokens = revokedAccessTokens;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Refresh token cleanup service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var now = DateTime.UtcNow;
                var refreshCount = await _refreshTokens.DeleteExpiredOrRevokedAsync(now, stoppingToken);
                if (refreshCount > 0)
                {
                    _logger.LogInformation("Deleted {Count} expired or revoked refresh tokens.", refreshCount);
                }

                var revokedCount = await _revokedAccessTokens.DeleteExpiredAsync(now, stoppingToken);
                if (revokedCount > 0)
                {
                    _logger.LogInformation("Deleted {Count} expired revoked access tokens.", revokedCount);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Refresh token cleanup failed.");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}
