namespace MposApi.Application.Common;

public class Result
{
    public bool IsSuccess { get; }

    public string? Error { get; }

    public IReadOnlyList<string> Errors { get; }

    protected Result(bool isSuccess, string? error, IReadOnlyList<string>? errors = null)
    {
        IsSuccess = isSuccess;
        Error = error;
        Errors = errors ?? (error is null ? [] : [error]);
    }

    public static Result Success() => new(true, null);

    public static Result Failure(string error) => new(false, error);

    public static Result Failure(IReadOnlyList<string> errors) => new(false, errors.FirstOrDefault(), errors);
}

public sealed class Result<T> : Result
{
    public T? Value { get; }

    private Result(T value) : base(true, null)
    {
        Value = value;
    }

    private Result(string error, IReadOnlyList<string>? errors = null) : base(false, error, errors)
    {
        Value = default;
    }

    public static Result<T> Success(T value) => new(value);

    public new static Result<T> Failure(string error) => new(error);

    public new static Result<T> Failure(IReadOnlyList<string> errors) => new(errors.FirstOrDefault() ?? "Operation failed.", errors);
}
