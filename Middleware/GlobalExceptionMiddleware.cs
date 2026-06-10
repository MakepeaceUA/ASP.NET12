using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ShoppingCartApi.Exceptions;

namespace ShoppingCartApi.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/problem+json";

        var problemDetails = exception switch
        {
            ProductNotFoundException productNotFound => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.4",
                Title = "Товар не найден",
                Status = (int)HttpStatusCode.NotFound,
                Detail = productNotFound.Message,
                Instance = context.Request.Path,
                Extensions = { ["productId"] = productNotFound.ProductId }
            },

            ValidationException validation => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                Title = "Ошибка валидации",
                Status = (int)HttpStatusCode.BadRequest,
                Detail = validation.Message,
                Instance = context.Request.Path,
                Extensions = { ["errors"] = validation.Errors }
            },

            ArgumentException argument => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                Title = "Некорректные параметры запроса",
                Status = (int)HttpStatusCode.BadRequest,
                Detail = argument.Message,
                Instance = context.Request.Path
            },

            _ => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1",
                Title = "Внутренняя ошибка сервера",
                Status = (int)HttpStatusCode.InternalServerError,
                Detail = "Произошла непредвиденная ошибка. Пожалуйста, попробуйте позже.",
                Instance = context.Request.Path
            }
        };

        if (problemDetails.Status >= 500)
        {
            _logger.LogError(exception, "Необработанное исключение: {Message}", exception.Message);
        }
        else
        {
            _logger.LogWarning("Ошибка клиента ({StatusCode}): {Message}", problemDetails.Status, exception.Message);
        }

        context.Response.StatusCode = problemDetails.Status ?? (int)HttpStatusCode.InternalServerError;

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        var json = JsonSerializer.Serialize(problemDetails, options);
        await context.Response.WriteAsync(json);
    }
}