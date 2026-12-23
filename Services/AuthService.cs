using Microsoft.AspNetCore.Identity;
using MongoDB.Bson;
using TeamTasks.Api.Dtos;
using TeamTasks.Api.Exceptions;
using TeamTasks.Api.Models;
using TeamTasks.Api.Repositories;

namespace TeamTasks.Api.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly TokenService _tokenService;
    private readonly EmailService _emailService;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IRevokedAccessTokenRepository _revokedAccessTokens;
    private readonly ICurrentUserService _currentUser;

    public AuthService(
        UserManager<AppUser> userManager,
        TokenService tokenService,
        EmailService emailService,
        IRefreshTokenRepository refreshTokens,
        IRevokedAccessTokenRepository revokedAccessTokens,
        ICurrentUserService currentUser)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _emailService = emailService;
        _refreshTokens = refreshTokens;
        _revokedAccessTokens = revokedAccessTokens;
        _currentUser = currentUser;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ValidationAppException("Email and password are required.");
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _userManager.FindByEmailAsync(email) != null)
        {
            throw new ConflictAppException("Email is already registered.");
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
            throw new ValidationAppException(created.Errors.FirstOrDefault()?.Description ?? "Registration failed.");
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "User");
        if (!roleResult.Succeeded)
        {
            throw new ValidationAppException(roleResult.Errors.FirstOrDefault()?.Description ?? "User role could not be assigned.");
        }

        await _emailService.SendWelcomeEmailAsync(email, cancellationToken);
        return await CreateAuthResponseAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ValidationAppException("Email and password are required.");
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            throw new UnauthorizedAppException("Invalid email or password.");
        }

        return await CreateAuthResponseAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new ValidationAppException("Refresh token is required.");
        }

        var stored = await GetActiveRefreshTokenAsync(request.RefreshToken, cancellationToken);
        var user = await _userManager.FindByIdAsync(stored.UserId);
        if (user == null)
        {
            throw new UnauthorizedAppException("Invalid refresh token.");
        }

        stored.RevokedAt = DateTime.UtcNow;
        await _refreshTokens.ReplaceAsync(stored, cancellationToken);
        return await CreateAuthResponseAsync(user, cancellationToken);
    }

    public async Task<AuthLogoutResponse> LogoutAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new ValidationAppException("Refresh token is required.");
        }

        var tokenHash = _tokenService.HashRefreshToken(request.RefreshToken);
        var stored = await _refreshTokens.GetByHashAsync(tokenHash, cancellationToken);
        if (stored != null && stored.RevokedAt == null)
        {
            stored.RevokedAt = DateTime.UtcNow;
            await _refreshTokens.ReplaceAsync(stored, cancellationToken);
        }

        var jti = _currentUser.Jti;
        if (!string.IsNullOrWhiteSpace(jti) && !await _revokedAccessTokens.ExistsAsync(jti, cancellationToken))
        {
            var expiresAt = DateTime.UtcNow.AddMinutes(15);
            if (long.TryParse(_currentUser.Exp, out var expSeconds))
            {
                expiresAt = DateTimeOffset.FromUnixTimeSeconds(expSeconds).UtcDateTime;
            }

            await _revokedAccessTokens.InsertAsync(
                new RevokedAccessToken
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    Jti = jti,
                    ExpiresAt = expiresAt,
                    RevokedAt = DateTime.UtcNow
                },
                cancellationToken);
        }

        return new AuthLogoutResponse { Message = "Logout successfully....." };
    }

    private async Task<AuthResponse> CreateAuthResponseAsync(AppUser user, CancellationToken cancellationToken)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.Contains("Admin", StringComparer.OrdinalIgnoreCase)
            ? "Admin"
            : roles.FirstOrDefault() ?? user.Role;

        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            Role = role,
            Token = _tokenService.CreateToken(user, role),
            RefreshToken = await IssueRefreshTokenAsync(user.Id, cancellationToken)
        };
    }

    private async Task<string> IssueRefreshTokenAsync(string userId, CancellationToken cancellationToken)
    {
        var refreshToken = _tokenService.CreateRefreshToken();
        await _refreshTokens.InsertAsync(
            new RefreshToken
            {
                Id = ObjectId.GenerateNewId().ToString(),
                UserId = userId,
                TokenHash = _tokenService.HashRefreshToken(refreshToken),
                ExpiresAt = _tokenService.GetRefreshTokenExpiry(),
                CreatedAt = DateTime.UtcNow
            },
            cancellationToken);
        return refreshToken;
    }

    private async Task<RefreshToken> GetActiveRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var stored = await _refreshTokens.GetByHashAsync(_tokenService.HashRefreshToken(refreshToken), cancellationToken);
        if (stored == null || stored.RevokedAt != null || stored.ExpiresAt <= DateTime.UtcNow)
        {
            throw new UnauthorizedAppException("Invalid refresh token.");
        }

        return stored;
    }
}
