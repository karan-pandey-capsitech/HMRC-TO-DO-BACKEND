namespace TeamTasks.Api.Exceptions;

public class AppException : Exception
{
    public int StatusCode { get; }

    public AppException(string message, int statusCode) : base(message)
    {
        StatusCode = statusCode;
    }
}

public sealed class ValidationAppException : AppException
{
    public ValidationAppException(string message) : base(message, StatusCodes.Status400BadRequest)
    {
    }
}

public sealed class UnauthorizedAppException : AppException
{
    public UnauthorizedAppException(string message) : base(message, StatusCodes.Status401Unauthorized)
    {
    }
}

public sealed class ForbiddenAppException : AppException
{
    public ForbiddenAppException(string message) : base(message, StatusCodes.Status403Forbidden)
    {
    }
}

public sealed class NotFoundAppException : AppException
{
    public NotFoundAppException(string message) : base(message, StatusCodes.Status404NotFound)
    {
    }
}

public sealed class ConflictAppException : AppException
{
    public ConflictAppException(string message) : base(message, StatusCodes.Status409Conflict)
    {
    }
}
