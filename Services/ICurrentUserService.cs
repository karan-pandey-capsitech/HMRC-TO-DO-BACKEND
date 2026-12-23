namespace TeamTasks.Api.Services;

public interface ICurrentUserService
{
    string UserId { get; }
    bool IsAdmin { get; }
    string? Jti { get; }
    string? Exp { get; }
}
