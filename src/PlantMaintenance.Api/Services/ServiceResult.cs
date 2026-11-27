namespace PlantMaintenance.Api.Services;

public enum ResultStatus
{
    Ok,
    NotFound,
    Invalid,
    Conflict,
}

/// <summary>
/// Outcome of a service operation. Expected failures (unknown id, bad input, a rule that
/// blocks the change) are returned as values; controllers map them to HTTP status codes.
/// </summary>
public record ServiceResult<T>
{
    public ResultStatus Status { get; private init; }
    public T? Value { get; private init; }
    public string? Error { get; private init; }
    public IDictionary<string, string[]>? Errors { get; private init; }

    public static ServiceResult<T> Ok(T value) => new() { Status = ResultStatus.Ok, Value = value };

    public static ServiceResult<T> NotFound() => new() { Status = ResultStatus.NotFound };

    public static ServiceResult<T> Conflict(string error) => new() { Status = ResultStatus.Conflict, Error = error };

    public static ServiceResult<T> Invalid(string field, string error) =>
        new() { Status = ResultStatus.Invalid, Errors = new Dictionary<string, string[]> { [field] = [error] } };
}
