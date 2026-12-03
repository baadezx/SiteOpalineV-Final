using System.Net;

namespace Opaline_PF.Services;

public class ApiResult<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public string? Error { get; init; }
    public List<string> Errors { get; init; } = new();
    public HttpStatusCode? StatusCode { get; init; }
    public bool NotFound => StatusCode == HttpStatusCode.NotFound;
    public bool Unauthorized => StatusCode == HttpStatusCode.Unauthorized;

    public static ApiResult<T> Ok(T data, HttpStatusCode code) => new() { Success = true, Data = data, StatusCode = code };
    public static ApiResult<T> Fail(string error, HttpStatusCode? code = null, List<string>? errors = null)
        => new() { Success = false, Error = error, StatusCode = code, Errors = errors ?? new List<string> { error } };
}
