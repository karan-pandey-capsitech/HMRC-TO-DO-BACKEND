using TeamTasks.Api.Models;

namespace TeamTasks.Api.Repositories;

public interface IRefreshTokenRepository
{
    Task InsertAsync(RefreshToken refreshToken, CancellationToken cancellationToken);
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken);
    Task ReplaceAsync(RefreshToken refreshToken, CancellationToken cancellationToken);
    Task<long> DeleteExpiredOrRevokedAsync(DateTime utcNow, CancellationToken cancellationToken);
}
