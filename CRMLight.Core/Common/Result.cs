namespace CRMLight.Core.Common;

/// <summary>
/// Represents the result of an operation that may succeed or fail.
/// Provides a functional approach to error handling without exceptions for expected failures.
/// </summary>
/// <typeparam name="T">The type of the success value</typeparam>
public sealed class Result<T>
{
    /// <summary>
    /// Gets a value indicating whether the operation succeeded
    /// </summary>
    public bool IsSuccess { get; }

    /// <summary>
    /// Gets a value indicating whether the operation failed
    /// </summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>
    /// Gets the success value. Only valid when IsSuccess is true.
    /// </summary>
    public T? Value { get; }

    /// <summary>
    /// Gets the error message. Only valid when IsFailure is true.
    /// </summary>
    public string? Error { get; }

    /// <summary>
    /// Gets the exception that caused the failure, if any
    /// </summary>
    public Exception? Exception { get; }

    private Result(bool isSuccess, T? value, string? error, Exception? exception = null)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
        Exception = exception;
    }

    /// <summary>
    /// Creates a successful result with the given value
    /// </summary>
    public static Result<T> Success(T value) => new(true, value, null);

    /// <summary>
    /// Creates a failed result with the given error message
    /// </summary>
    public static Result<T> Failure(string error, Exception? exception = null) =>
        new(false, default, error, exception);

    /// <summary>
    /// Executes the success action if the result is successful, otherwise executes the failure action
    /// </summary>
    public Result<T> Match(Action<T> onSuccess, Action<string> onFailure)
    {
        if (IsSuccess && Value != null)
        {
            onSuccess(Value);
        }
        else if (IsFailure && Error != null)
        {
            onFailure(Error);
        }

        return this;
    }

    /// <summary>
    /// Maps the success value to a new type
    /// </summary>
    public Result<TNew> Map<TNew>(Func<T, TNew> mapper)
    {
        if (IsFailure)
        {
            return Result<TNew>.Failure(Error!, Exception);
        }

        try
        {
            return Result<TNew>.Success(mapper(Value!));
        }
        catch (Exception ex)
        {
            return Result<TNew>.Failure($"Mapping failed: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Returns the value if successful, otherwise throws an exception
    /// </summary>
    public T ValueOrThrow()
    {
        if (IsFailure)
        {
            throw new InvalidOperationException(Error, Exception);
        }

        return Value!;
    }

    /// <summary>
    /// Returns the value if successful, otherwise returns the default value
    /// </summary>
    public T? ValueOrDefault(T? defaultValue = default) =>
        IsSuccess ? Value : defaultValue;
}

/// <summary>
/// Non-generic result for operations that don't return a value
/// </summary>
public sealed class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string? Error { get; }
    public Exception? Exception { get; }

    private Result(bool isSuccess, string? error, Exception? exception = null)
    {
        IsSuccess = isSuccess;
        Error = error;
        Exception = exception;
    }

    /// <summary>
    /// Creates a successful result
    /// </summary>
    public static Result Success() => new(true, null);

    /// <summary>
    /// Creates a failed result with the given error message
    /// </summary>
    public static Result Failure(string error, Exception? exception = null) =>
        new(false, error, exception);

    /// <summary>
    /// Executes the appropriate action based on success or failure
    /// </summary>
    public Result Match(Action onSuccess, Action<string> onFailure)
    {
        if (IsSuccess)
        {
            onSuccess();
        }
        else if (Error != null)
        {
            onFailure(Error);
        }

        return this;
    }

    /// <summary>
    /// Returns a Result<T> from this Result
    /// </summary>
    public Result<T> WithValue<T>(T value) =>
        IsSuccess ? Result<T>.Success(value) : Result<T>.Failure(Error!, Exception);
}
