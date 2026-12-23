using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TeamTasks.Api.Exceptions;

namespace TeamTasks.Api.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal User =>
        _httpContextAccessor.HttpContext?.User
        ?? throw new UnauthorizedAppException("User is not authenticated.");

    public string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAppException("User id is missing from the token.");

    public bool IsAdmin => User.IsInRole("Admin");

    public string? Jti => User.FindFirstValue(JwtRegisteredClaimNames.Jti);

    public string? Exp => User.FindFirstValue(JwtRegisteredClaimNames.Exp);
}
