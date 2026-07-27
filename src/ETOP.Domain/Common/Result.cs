namespace ETOP.Domain.Common;

public class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? Error { get; }
    public IReadOnlyList<string> Errors { get; }

    private Result(T value)
    {
        IsSuccess = true;
        Value = value;
        Errors = Array.Empty<string>();
    }

    private Result(string error)
    {
        IsSuccess = false;
        Error = error;
        Errors = new[] { error };
    }

    private Result(IEnumerable<string> errors)
    {
        IsSuccess = false;
        Errors = errors.ToArray();
    }

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(string error) => new(error);
    public static Result<T> Failure(IEnumerable<string> errors) => new(errors);

    public TResult Match<TResult>(Func<T, TResult> success, Func<IReadOnlyList<string>, TResult> failure)
        => IsSuccess ? success(Value!) : failure(Errors);
}

public class Result
{
    public bool IsSuccess { get; }
    public string? Error { get; }
    public IReadOnlyList<string> Errors { get; }

    private Result(bool isSuccess, string? error, IEnumerable<string> errors)
    {
        IsSuccess = isSuccess;
        Error = error;
        Errors = errors.ToArray();
    }

    public static Result Success() => new(true, null, Array.Empty<string>());
    public static Result Failure(string error) => new(false, error, new[] { error });
    public static Result Failure(IEnumerable<string> errors) => new(false, null, errors);
}
