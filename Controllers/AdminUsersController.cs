using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Dtos;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Policy = "AdminOnly")]

public class AdminUsersController : ControllerBase
{
    private readonly MongoDbContext _db;

    public AdminUsersController(MongoDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<UserResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var users = await _db.Users
            .Find(_ => true)
            .ToListAsync(cancellationToken);

        var response = users.Select(user => new UserResponse
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            Role = user.Role,
            CreatedAt = user.CreatedAt
        }).ToList();

        return Ok(response);
    }
}