using ShoppingCartApi.Exceptions;

namespace ShoppingCartApi.Middleware;

public class LogContextMiddleware
{
    private readonly RequestDelegate _next;
    private const string UserIdCookieName = "UserId";

    public LogContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ILogger<LogContextMiddleware> logger)
    {
        string userIdContext = "Anonymous";

        if (context.Request.Cookies.TryGetValue(UserIdCookieName, out var userIdStr))
        {
            if (!Guid.TryParse(userIdStr, out var parsedGuid))
            {
                logger.LogWarning("Обнаружен некорректный формат куки UserId: {InvalidValue}", userIdStr);
                throw new ValidationException("UserId", "Идентификатор пользователя в куки имеет некорректный формат (ожидался GUID).");
            }
            userIdContext = parsedGuid.ToString();
        }

        using (logger.BeginScope(new Dictionary<string, object>
               {
                   ["UserId"] = userIdContext,
                   ["RequestPath"] = context.Request.Path.Value ?? string.Empty,
                   ["Method"] = context.Request.Method
               }))
        {
            await _next(context);
        }
    }
}