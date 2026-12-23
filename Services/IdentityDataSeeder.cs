using Microsoft.AspNetCore.Identity;
using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Services;

public class IdentityDataSeeder
{
    private readonly MongoDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<AppRole> _roleManager;
    private readonly ILookupNormalizer _normalizer;

    public IdentityDataSeeder(
        MongoDbContext db,
        UserManager<AppUser> userManager,
        RoleManager<AppRole> roleManager,
        ILookupNormalizer normalizer)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
        _normalizer = normalizer;
    }

    public async Task SeedAsync(string? adminEmail, string? adminPassword)
    {
        await EnsureRoleAsync("User");
        await EnsureRoleAsync("Admin");
        await MigrateExistingUsersAsync();

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            return;
        }

        var email = adminEmail.Trim().ToLowerInvariant();
        var admin = await _userManager.FindByEmailAsync(email);
        if (admin == null)
        {
            admin = new AppUser
            {
                Email = email,
                UserName = email,
                Role = "Admin",
                CreatedAt = DateTime.UtcNow,
                EmailConfirmed = true
            };

            var created = await _userManager.CreateAsync(admin, adminPassword);
            if (!created.Succeeded)
            {
                var errors = string.Join(" ", created.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Admin user could not be created. {errors}");
            }
        }

        if (!await _userManager.IsInRoleAsync(admin, "Admin"))
        {
            await _userManager.AddToRoleAsync(admin, "Admin");
        }
    }

    private async Task EnsureRoleAsync(string roleName)
    {
        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            var created = await _roleManager.CreateAsync(new AppRole { Name = roleName });
            if (!created.Succeeded)
            {
                var errors = string.Join(" ", created.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Role {roleName} could not be created. {errors}");
            }
        }
    }

    private async Task MigrateExistingUsersAsync()
    {
        var users = await _db.Users.Find(_ => true).ToListAsync();
        foreach (var user in users)
        {
            var changed = false;
            var email = (user.Email ?? string.Empty).Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(user.UserName))
            {
                user.UserName = email;
                changed = true;
            }

            var normalizedEmail = _normalizer.NormalizeEmail(email);
            if (user.NormalizedEmail != normalizedEmail)
            {
                user.NormalizedEmail = normalizedEmail;
                changed = true;
            }

            var normalizedUserName = _normalizer.NormalizeName(user.UserName);
            if (user.NormalizedUserName != normalizedUserName)
            {
                user.NormalizedUserName = normalizedUserName;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(user.SecurityStamp))
            {
                user.SecurityStamp = Guid.NewGuid().ToString();
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(user.ConcurrencyStamp))
            {
                user.ConcurrencyStamp = Guid.NewGuid().ToString();
                changed = true;
            }

            if (user.Roles.Count == 0)
            {
                user.Roles.Add(string.IsNullOrWhiteSpace(user.Role) ? "User" : user.Role);
                changed = true;
            }

            if (changed)
            {
                await _db.Users.ReplaceOneAsync(u => u.Id == user.Id, user);
            }
        }
    }
}
