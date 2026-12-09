namespace PGManagement.Domain.Exceptions;

public abstract class AppException(string message, int statusCode, string errorCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string ErrorCode { get; } = errorCode;
}

public sealed class BadRequestException(string message)
    : AppException(message, 400, "bad_request");

public sealed class UnauthorizedException(string message = "Authentication is required.")
    : AppException(message, 401, "unauthorized");

public sealed class ForbiddenException(string message = "You do not have permission to perform this action.")
    : AppException(message, 403, "forbidden");

public sealed class NotFoundException(string message)
    : AppException(message, 404, "not_found");

public sealed class ConflictException(string message)
    : AppException(message, 409, "conflict");
