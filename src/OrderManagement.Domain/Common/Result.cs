namespace OrderManagement.Domain.Common;

public class Result
{
    protected Result(IReadOnlyList<Error> errors) => Errors = errors;

    public IReadOnlyList<Error> Errors { get; }

    public bool IsSuccess => Errors.Count == 0;

    public bool IsFailure => !IsSuccess;

    public Error Error => IsFailure
        ? Errors[0]
        : throw new InvalidOperationException("Um resultado de sucesso não possui erro.");

    public static Result Success() => new([]);

    public static Result Failure(Error error) => new([error]);

    public static Result Failure(IEnumerable<Error> errors) => new(RequireAny(errors));

    public static Result<T> Success<T>(T value) => Result<T>.Success(value);

    public static Result<T> Failure<T>(Error error) => Result<T>.Failure([error]);

    public static Result<T> Failure<T>(IEnumerable<Error> errors) => Result<T>.Failure(errors);

    protected static IReadOnlyList<Error> RequireAny(IEnumerable<Error> errors)
    {
        var list = errors.ToList();
        return list.Count == 0
            ? throw new ArgumentException("Uma falha precisa de ao menos um erro.", nameof(errors))
            : list;
    }
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, IReadOnlyList<Error> errors) : base(errors) => _value = value;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Um resultado de falha não possui valor.");

    public static Result<T> Success(T value) => new(value, []);

    public static new Result<T> Failure(IEnumerable<Error> errors) => new(default, RequireAny(errors));

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure([error]);
}
