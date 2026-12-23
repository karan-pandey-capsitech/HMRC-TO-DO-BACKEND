using TeamTasks.Api.Models;

namespace TeamTasks.Api.Repositories;

public interface IRevokedAccessTokenRepository
{
    Task<bool> IsRevokedAsync(string jti, DateTime utcNow, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string jti, CancellationToken cancellationToken);
    Task InsertAsync(RevokedAccessToken token, CancellationToken cancellationToken);
    Task<long> DeleteExpiredAsync(DateTime utcNow, CancellationToken cancellationToken);
}
