using TeamTasks.Api.Dtos;

namespace TeamTasks.Api.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken);
    Task<AuthLogoutResponse> LogoutAsync(RefreshTokenRequest request, CancellationToken cancellationToken);
}
