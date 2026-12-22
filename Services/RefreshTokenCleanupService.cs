using MongoDB.Driver;
using TeamTasks.Api.Data;

namespace TeamTasks.Api.Services;

public class RefreshTokenCleanupService : BackgroundService
{
    private readonly MongoDbContext _db;
    private readonly ILogger<RefreshTokenCleanupService> _logger;

    public RefreshTokenCleanupService(
        MongoDbContext db,
        ILogger<RefreshTokenCleanupService> logger)
    {
        _db = db;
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
                var result = await _db.RefreshTokens.DeleteManyAsync(
                    t => t.ExpiresAt <= now || t.RevokedAt != null,
                    stoppingToken);

                if (result.DeletedCount > 0)
                {
                    _logger.LogInformation(
                        "Deleted {Count} expired or revoked refresh tokens.",
                        result.DeletedCount);
                }

                var revokedAccessResult = await _db.RevokedAccessTokens.DeleteManyAsync(
                    t => t.ExpiresAt <= now,
                    stoppingToken);

                if (revokedAccessResult.DeletedCount > 0)
                {
                    _logger.LogInformation(
                        "Deleted {Count} expired revoked access tokens.",
                        revokedAccessResult.DeletedCount);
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
