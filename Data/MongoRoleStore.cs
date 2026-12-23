using Microsoft.AspNetCore.Identity;
using MongoDB.Driver;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Data;

public class MongoRoleStore : IRoleStore<AppRole>
{
    private readonly IMongoCollection<AppRole> _roles;

    public MongoRoleStore(MongoDbContext db)
    {
        _roles = db.Roles;
    }

    public async Task<IdentityResult> CreateAsync(AppRole role, CancellationToken cancellationToken)
    {
        if (!MongoDB.Bson.ObjectId.TryParse(role.Id, out _))
        {
            role.Id = MongoDB.Bson.ObjectId.GenerateNewId().ToString();
        }

        await _roles.InsertOneAsync(role, cancellationToken: cancellationToken);
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> UpdateAsync(AppRole role, CancellationToken cancellationToken)
    {
        role.ConcurrencyStamp = Guid.NewGuid().ToString();
        var result = await _roles.ReplaceOneAsync(
            r => r.Id == role.Id,
            role,
            cancellationToken: cancellationToken);

        return result.MatchedCount == 1
            ? IdentityResult.Success
            : IdentityResult.Failed(new IdentityError { Description = "Role was not found." });
    }

    public async Task<IdentityResult> DeleteAsync(AppRole role, CancellationToken cancellationToken)
    {
        await _roles.DeleteOneAsync(r => r.Id == role.Id, cancellationToken);
        return IdentityResult.Success;
    }

    public Task<string> GetRoleIdAsync(AppRole role, CancellationToken cancellationToken)
        => Task.FromResult(role.Id);

    public Task<string?> GetRoleNameAsync(AppRole role, CancellationToken cancellationToken)
        => Task.FromResult(role.Name);

    public Task SetRoleNameAsync(AppRole role, string? roleName, CancellationToken cancellationToken)
    {
        role.Name = roleName;
        return Task.CompletedTask;
    }

    public Task<string?> GetNormalizedRoleNameAsync(AppRole role, CancellationToken cancellationToken)
        => Task.FromResult(role.NormalizedName);

    public Task SetNormalizedRoleNameAsync(AppRole role, string? normalizedName, CancellationToken cancellationToken)
    {
        role.NormalizedName = normalizedName;
        return Task.CompletedTask;
    }

    public async Task<AppRole?> FindByIdAsync(string roleId, CancellationToken cancellationToken)
        => await _roles.Find(r => r.Id == roleId).FirstOrDefaultAsync(cancellationToken);

    public async Task<AppRole?> FindByNameAsync(string normalizedRoleName, CancellationToken cancellationToken)
        => await _roles.Find(r => r.NormalizedName == normalizedRoleName).FirstOrDefaultAsync(cancellationToken);

    public void Dispose()
    {
    }
}
