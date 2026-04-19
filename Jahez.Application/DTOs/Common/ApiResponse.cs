namespace Jahez.Application.DTOs.Common;

/// Generic API response wrapper
/// Used to standardize all API responses
/// <typeparam name="T">Type of data being returned</typeparam>
public class ApiResponse<T>
{
    /// Was the request successful?
    public bool Success { get; set; }

    /// Response message
    public string Message { get; set; } = string.Empty;

    /// Response data (can be null if error)
    public T? Data { get; set; }

    /// List of errors (if any)
    public List<string>? Errors { get; set; }

    /// HTTP status code
    public int StatusCode { get; set; }

    /// Success response factory method
    public static ApiResponse<T> SuccessResponse(T data, string message = "Success")
    {
        return new ApiResponse<T>
        {
            Success = true,
            Message = message,
            Data = data,
            StatusCode = 200
        };
    }

    /// Error response factory method
    public static ApiResponse<T> ErrorResponse(string message, int statusCode = 400, List<string>? errors = null)
    {
        return new ApiResponse<T>
        {
            Success = false,
            Message = message,
            Data = default,
            Errors = errors,
            StatusCode = statusCode
        };
    }
}