using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using TeamTasks.Api.Data;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Models;
using TeamTasks.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public class AuthController : ControllerBase
{
    private readonly MongoDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly TokenService _tokenService;
    private readonly EmailService _emailService;

    public AuthController(
        MongoDbContext db,
        UserManager<AppUser> userManager,
        TokenService tokenService,
        EmailService emailService)
    {
        _db = db;
        _userManager = userManager;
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

    private async Task<AuthResponse> CreateAuthResponseAsync(AppUser user, CancellationToken cancellationToken)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.Contains("Admin", StringComparer.OrdinalIgnoreCase) ? "Admin" : roles.FirstOrDefault() ?? user.Role;

        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            Role = role,
            Token = _tokenService.CreateToken(user, role),
            RefreshToken = await IssueRefreshTokenAsync(user.Id, cancellationToken)
        };
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new ApiErrorResponse { Message = "Email and password are required." });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing != null)
        {
            return Conflict(new ApiErrorResponse { Message = "Email is already registered." });
        }

        var user = new AppUser
        {
            Email = email,
            UserName = email,
            Role = "User",
            CreatedAt = DateTime.UtcNow
        };

        var created = await _userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            var message = created.Errors.FirstOrDefault()?.Description ?? "Registration failed.";
            return BadRequest(new ApiErrorResponse { Message = message });
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "User");
        if (!roleResult.Succeeded)
        {
            var message = roleResult.Errors.FirstOrDefault()?.Description ?? "User role could not be assigned.";
            return BadRequest(new ApiErrorResponse { Message = message });
        }

        await _emailService.SendWelcomeEmailAsync(email, cancellationToken);

        return Ok(await CreateAuthResponseAsync(user, cancellationToken));
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new ApiErrorResponse { Message = "Email and password are required." });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(email);

        if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            return Unauthorized(new ApiErrorResponse { Message = "Invalid email or password." });
        }

        return Ok(await CreateAuthResponseAsync(user, cancellationToken));
    }

    [AllowAnonymous]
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

        var user = await _userManager.FindByIdAsync(stored.UserId);
        if (user == null)
        {
            return Unauthorized(new ApiErrorResponse { Message = "Invalid refresh token." });
        }

        stored.RevokedAt = DateTime.UtcNow;
        await _db.RefreshTokens.ReplaceOneAsync(
            t => t.Id == stored.Id,
            stored,
            cancellationToken: cancellationToken);

        return Ok(await CreateAuthResponseAsync(user, cancellationToken));
    }

    [Authorize]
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

        var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        if (!string.IsNullOrWhiteSpace(jti))
        {
            var alreadyRevoked = await _db.RevokedAccessTokens
                .Find(t => t.Jti == jti)
                .AnyAsync(cancellationToken);

            if (!alreadyRevoked)
            {
                var expiresAt = DateTime.UtcNow.AddMinutes(15);
                var expClaim = User.FindFirstValue(JwtRegisteredClaimNames.Exp);
                if (long.TryParse(expClaim, out var expSeconds))
                {
                    expiresAt = DateTimeOffset.FromUnixTimeSeconds(expSeconds).UtcDateTime;
                }

                await _db.RevokedAccessTokens.InsertOneAsync(
                    new RevokedAccessToken
                    {
                        Id = ObjectId.GenerateNewId().ToString(),
                        Jti = jti,
                        ExpiresAt = expiresAt,
                        RevokedAt = DateTime.UtcNow
                    },
                    cancellationToken: cancellationToken);
            }
        }

        return Ok(new AuthLogoutResponse
        {
            Message = "Logout successfully....."
        });
    }
}
