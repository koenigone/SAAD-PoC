namespace AttendanceMonitoring.Api
{
    // logs every 401 and 403 with the user's id and the route only (table 6, OWASP A09): no codes, tokens, names or emails
    internal sealed class AccessLogging
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<AccessLogging> _logger;

        public AccessLogging(RequestDelegate next, ILogger<AccessLogging> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            await _next(context);

            if (context.Response.StatusCode is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden)
            {
                _logger.LogWarning("Access refused with {StatusCode} for user {UserId} on {Method} {Path}",
                    context.Response.StatusCode, context.User.GetUserId(), context.Request.Method, context.Request.Path);
            }
        }
    }
}
