using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Models;
using TeamTasks.Api.Services; 
using Microsoft.AspNetCore.Authorization;
namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly MongoDbContext _db;
    private readonly PasswordService _passwordService;
   private readonly TokenService _tokenService;
    public AuthController(
        MongoDbContext db,
        PasswordService passwordService,
        TokenService tokenService)
    {
        _db = db;
        _passwordService = passwordService;
         _tokenService = tokenService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest("Email and password are required.");
        }

        var email = request.Email.Trim().ToLowerInvariant();

        var existing = await _db.Users
            .Find(u => u.Email == email) 
            .FirstOrDefaultAsync(cancellationToken);

        if (existing != null)
        {
            return Conflict("Email is already registered.");
        }

        var user = new AppUser
        {
            Id = ObjectId.GenerateNewId().ToString(),
            Email = email,
            Role = "User",
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordService.Hash(user, request.Password);

        await _db.Users.InsertOneAsync(user, cancellationToken: cancellationToken);

        var response = new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email,
            Role = user.Role,
            Token = _tokenService.CreateToken(user)
        };

        return Ok(response);
        
    }

       [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest("Email and password are required.");
        }

        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _db.Users
            .Find(u => u.Email == email)
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null)
        {
            return Unauthorized("Invalid email or password.");
        }

        if (!_passwordService.Verify(user, request.Password))
        {
            return Unauthorized("Invalid email or password.");
        }

        var response = new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email,
            Role = user.Role,
            Token = _tokenService.CreateToken(user)
        };

        return Ok(response);
    }
}
   