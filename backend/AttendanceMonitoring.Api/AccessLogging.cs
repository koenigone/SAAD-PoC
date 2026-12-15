namespace AttendanceMonitoring.Api;

/// <summary>
/// Logs every 401 and 403 with the user's ID and the route only (Table 6, OWASP A09):
/// no codes, tokens, names or emails.
/// </summary>
internal sealed class AccessLogging(RequestDelegate next, ILogger<AccessLogging> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);

        if (context.Response.StatusCode is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden)
        {
            logger.LogWarning("Access refused with {StatusCode} for user {UserId} on {Method} {Path}",
                context.Response.StatusCode, context.User.GetUserId(), context.Request.Method, context.Request.Path);
        }
    }
}
