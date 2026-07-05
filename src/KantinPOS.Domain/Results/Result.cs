namespace KantinPOS.Domain.Results;
public sealed record Error(string Code, string Message);
public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error? Error { get; }
    protected Result(bool isSuccess, Error? error) { IsSuccess = isSuccess; Error = error; }
    public static Result Success() => new(true, null);
    public static Result Failure(Error error) => new(false, error ?? throw new ArgumentNullException(nameof(error)));
}
public sealed class Result<T> : Result
{
    private readonly T? _value;
    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("Failure result has no value.");
    private Result(bool isSuccess, T? value, Error? error) : base(isSuccess, error) => _value = value;
    public static Result<T> Success(T value) => new(true, value, null);
    public static new Result<T> Failure(Error error) => new(false, default, error ?? throw new ArgumentNullException(nameof(error)));
}
