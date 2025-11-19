public static class ApiResponse
{
    public static IResult Success(object? data, string message = "Success", int httpCode = 200)
        => Results.Json(new { HttpCode = httpCode, Message = message, Data = data, Error = (string?)null });

    public static IResult Error(string message, int httpCode = 500, string? error = null)
        => Results.Json(new { HttpCode = httpCode, Message = message, Data = (object?)null, Error = error });
}
