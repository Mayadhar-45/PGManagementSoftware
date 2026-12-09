namespace PGManagement.Application.Common.Models;

public sealed record OperationResult<T>(
    bool Succeeded,
    T? Value,
    int StatusCode,
    string? ErrorCode,
    string? ErrorMessage)
{
    public static OperationResult<T> Success(T value) =>
        new(true, value, 200, null, null);

    public static OperationResult<T> Conflict(string errorMessage, string errorCode = "conflict") =>
        new(false, default, 409, errorCode, errorMessage);

    public static OperationResult<T> Unauthorized(string errorMessage, string errorCode = "unauthorized") =>
        new(false, default, 401, errorCode, errorMessage);

    public static OperationResult<T> Forbidden(string errorMessage, string errorCode = "forbidden") =>
        new(false, default, 403, errorCode, errorMessage);

    public static OperationResult<T> BadRequest(string errorMessage, string errorCode = "bad_request") =>
        new(false, default, 400, errorCode, errorMessage);
}
