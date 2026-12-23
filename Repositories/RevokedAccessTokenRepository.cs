using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Repositories;

public class RevokedAccessTokenRepository : IRevokedAccessTokenRepository
{
    private readonly IMongoCollection<RevokedAccessToken> _revokedAccessTokens;

    public RevokedAccessTokenRepository(MongoDbContext db)
    {
        _revokedAccessTokens = db.RevokedAccessTokens;
    }

    public Task<bool> IsRevokedAsync(string jti, DateTime utcNow, CancellationToken cancellationToken = default)
        => _revokedAccessTokens.Find(t => t.Jti == jti && t.ExpiresAt > utcNow).AnyAsync(cancellationToken);

    public Task<bool> ExistsAsync(string jti, CancellationToken cancellationToken)
        => _revokedAccessTokens.Find(t => t.Jti == jti).AnyAsync(cancellationToken);

    public Task InsertAsync(RevokedAccessToken token, CancellationToken cancellationToken)
        => _revokedAccessTokens.InsertOneAsync(token, cancellationToken: cancellationToken);

    public async Task<long> DeleteExpiredAsync(DateTime utcNow, CancellationToken cancellationToken)
    {
        var result = await _revokedAccessTokens.DeleteManyAsync(t => t.ExpiresAt <= utcNow, cancellationToken);
        return result.DeletedCount;
    }
}
