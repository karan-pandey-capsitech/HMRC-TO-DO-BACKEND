using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Repositories;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly IMongoCollection<RefreshToken> _refreshTokens;

    public RefreshTokenRepository(MongoDbContext db)
    {
        _refreshTokens = db.RefreshTokens;
    }

    public Task InsertAsync(RefreshToken refreshToken, CancellationToken cancellationToken)
        => _refreshTokens.InsertOneAsync(refreshToken, cancellationToken: cancellationToken);

    public async Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken)
        => await _refreshTokens.Find(t => t.TokenHash == tokenHash).FirstOrDefaultAsync(cancellationToken);

    public Task ReplaceAsync(RefreshToken refreshToken, CancellationToken cancellationToken)
        => _refreshTokens.ReplaceOneAsync(t => t.Id == refreshToken.Id, refreshToken, cancellationToken: cancellationToken);

    public async Task<long> DeleteExpiredOrRevokedAsync(DateTime utcNow, CancellationToken cancellationToken)
    {
        var result = await _refreshTokens.DeleteManyAsync(
            t => t.ExpiresAt <= utcNow || t.RevokedAt != null,
            cancellationToken);
        return result.DeletedCount;
    }
}
