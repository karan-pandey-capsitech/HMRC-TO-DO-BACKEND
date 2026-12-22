using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Models;
using TeamTasks.Api.Services; 
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[EnableRateLimiting("auth")]
public class AuthController : ControllerBase 
{
    private readonly MongoDbContext _db;
    private readonly PasswordService _passwordService;
    private readonly TokenService _tokenService;
    private readonly EmailService _emailService;

    public AuthController(
        MongoDbContext db,
        PasswordService passwordService,
        TokenService tokenService,
        EmailService emailService)
    {
        _db = db;
        _passwordService = passwordService;
         _tokenService = tokenService;
         _emailService = emailService;
    }

        private async Task<string> IssueRefreshTokenAsync(string userId, CancellationToken cancellationToken)
    {
        var refreshToken = _tokenService.CreateRefreshToken();

        var entity = new RefreshToken
        {
            Id = ObjectId.GenerateNewId().ToString(),
            UserId = userId,
            TokenHash = _tokenService.HashRefreshToken(refreshToken),
            ExpiresAt = _tokenService.GetRefreshTokenExpiry(),
            CreatedAt = DateTime.UtcNow
        };

        await _db.RefreshTokens.InsertOneAsync(entity, cancellationToken: cancellationToken);
        return refreshToken;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new ApiErrorResponse { Message = "Email and password are required." });
        }

        var email = request.Email.Trim().ToLowerInvariant();

        var existing = await _db.Users
            .Find(u => u.Email == email) 
            .FirstOrDefaultAsync(cancellationToken);

        if (existing != null)
        {
            return Conflict(new ApiErrorResponse { Message = "Email is already registered." });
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
        await _emailService.SendWelcomeEmailAsync(email, cancellationToken);

        var response = new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email,
            Role = user.Role,
            Token = _tokenService.CreateToken(user),
            RefreshToken = await IssueRefreshTokenAsync(user.Id, cancellationToken)
        };

        return Ok(response);
        
    }

       [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new ApiErrorResponse { Message = "Email and password are required." });
        }

        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _db.Users
            .Find(u => u.Email == email)
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null)
        {
            return Unauthorized(new ApiErrorResponse { Message = "Invalid email or password." });
        }

        if (!_passwordService.Verify(user, request.Password))
        {
            return Unauthorized(new ApiErrorResponse { Message = "Invalid email or password." });
        }

        var response = new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email,
            Role = user.Role,
            Token = _tokenService.CreateToken(user),
            RefreshToken = await IssueRefreshTokenAsync(user.Id, cancellationToken)
        };

        return Ok(response);
    }

        [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return BadRequest(new ApiErrorResponse { Message = "Refresh token is required." });
        }

        var tokenHash = _tokenService.HashRefreshToken(request.RefreshToken);

        var stored = await _db.RefreshTokens
            .Find(t => t.TokenHash == tokenHash)
            .FirstOrDefaultAsync(cancellationToken);

        if (stored == null || stored.RevokedAt != null || stored.ExpiresAt <= DateTime.UtcNow)
        {
            return Unauthorized(new ApiErrorResponse { Message = "Invalid refresh token." });
        }

        var user = await _db.Users
            .Find(u => u.Id == stored.UserId)
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null)
        {
            return Unauthorized(new ApiErrorResponse { Message = "Invalid refresh token." });
        }

        stored.RevokedAt = DateTime.UtcNow;
        await _db.RefreshTokens.ReplaceOneAsync(
            t => t.Id == stored.Id,
            stored,
            cancellationToken: cancellationToken);

        var response = new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email,
            Role = user.Role,
            Token = _tokenService.CreateToken(user),
            RefreshToken = await IssueRefreshTokenAsync(user.Id, cancellationToken)
           
        };

        return Ok(response);
    }

   [HttpPost("logout")]
public async Task<IActionResult> Logout(RefreshTokenRequest request, CancellationToken cancellationToken)
{
    if (string.IsNullOrWhiteSpace(request.RefreshToken))
    {
        return BadRequest(new ApiErrorResponse { Message = "Refresh token is required." });
    }

    var tokenHash = _tokenService.HashRefreshToken(request.RefreshToken);

    var stored = await _db.RefreshTokens
        .Find(t => t.TokenHash == tokenHash)
        .FirstOrDefaultAsync(cancellationToken);

    if (stored != null && stored.RevokedAt == null)
    {
        stored.RevokedAt = DateTime.UtcNow;
        await _db.RefreshTokens.ReplaceOneAsync(
            t => t.Id == stored.Id,
            stored,
            cancellationToken: cancellationToken);
    }

    var response = new AuthLogoutResponse
    {
        Message = "Logout successfully....."
    };

    return Ok(response);
}
    
}
   