using Microsoft.AspNetCore.Identity;

namespace TeamTasks.Api.Models;

public class AppUser : IdentityUser
{
    public string Role { get; set; } = "User";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<string> Roles { get; set; } = new();
}
