namespace FitnessCenter.Application.Services;

public sealed record ServiceResult(bool Success, string Message)
{
    public static ServiceResult Ok(string message) => new(true, message);
    public static ServiceResult Fail(string message) => new(false, message);
}

public sealed record ServiceResult<T>(bool Success, string Message, T? Data = default)
{
    public static ServiceResult<T> Ok(T data, string message = "Success") => new(true, message, data);
    public static ServiceResult<T> Fail(string message) => new(false, message, default);
}
