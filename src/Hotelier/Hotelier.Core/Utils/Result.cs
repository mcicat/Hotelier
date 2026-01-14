using System;

namespace Hotelier.Core.Utils;

public readonly struct Result
{
    public bool IsSuccess { get; }
    public string? Error { get; }

    private Result(bool isSuccess, string? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true, null);
    public static Result Failure(string error) => new(false, string.IsNullOrWhiteSpace(error) ? "An error occurred." : error);

    public TResult Match<TResult>(Func<TResult> success, Func<string?, TResult> failure) =>
        IsSuccess ? success() : failure(Error);

    public void EnsureSuccess()
    {
        if (!IsSuccess)
        {
            throw new InvalidOperationException(Error ?? "Operation failed.");
        }
    }

    public override string ToString() => IsSuccess ? "Success" : $"Failure: {Error}";
}

public readonly struct Result<T>
{
    public bool IsSuccess { get; }
    public string? Error { get; }
    public T? Value { get; }
    public bool HasValue => IsSuccess;

    private Result(bool isSuccess, T? value, string? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public static Result<T> Success(T value) => new(true, value, null);
    public static Result<T> Failure(string error) => new(false, default, string.IsNullOrWhiteSpace(error) ? "An error occurred." : error);

    public Result<TResult> Map<TResult>(Func<T, TResult> mapper) =>
        IsSuccess ? Result<TResult>.Success(mapper(Value!)) : Result<TResult>.Failure(Error ?? "Operation failed.");

    public Result<TResult> Bind<TResult>(Func<T, Result<TResult>> binder) =>
        IsSuccess ? binder(Value!) : Result<TResult>.Failure(Error ?? "Operation failed.");

    public T UnwrapOr(T fallback) => IsSuccess && Value is not null ? Value : fallback;
    public T UnwrapOrDefault() => IsSuccess && Value is not null ? Value : default!;

    public TResult Match<TResult>(Func<T, TResult> success, Func<string?, TResult> failure) =>
        IsSuccess ? success(Value!) : failure(Error);

    public override string ToString() => IsSuccess ? $"Success({Value})" : $"Failure: {Error}";
}
