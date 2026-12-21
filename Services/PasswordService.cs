using Microsoft.AspNetCore.Identity;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Services;

public class PasswordService
{
    private readonly PasswordHasher<AppUser> _hasher = new();

    public string Hash(AppUser user, string password)
    {
        return _hasher.HashPassword(user, password);
    }

    public bool Verify(AppUser user, string password)
    {
        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Success
            || result == PasswordVerificationResult.SuccessRehashNeeded;
    }
}