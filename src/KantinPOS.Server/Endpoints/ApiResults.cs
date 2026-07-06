using KantinPOS.Contracts.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace KantinPOS.Server.Endpoints;

internal static class ApiResults
{
    public static IResult Validation(string code, string message) => Results.BadRequest(new ApiError(code, message));
    public static IResult NotFound(string code, string message) => Results.NotFound(new ApiError(code, message));
    public static IResult Conflict(string code, string message) => Results.Conflict(new ApiError(code, message));

    public static IResult FromValidationException(Exception exception) => exception switch
    {
        ArgumentOutOfRangeException ex => Validation("ValidationError", ex.Message),
        ArgumentException ex => Validation("ValidationError", ex.Message),
        InvalidOperationException ex => Conflict("InvalidState", ex.Message),
        _ => Results.Problem("Unexpected server error.")
    };

    public static bool IsUniqueViolation(DbUpdateException exception)
        => exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    public static bool IsForeignKeyViolation(DbUpdateException exception)
        => exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation };
}
