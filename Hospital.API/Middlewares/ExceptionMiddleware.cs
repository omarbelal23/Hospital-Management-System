using Microsoft.AspNetCore.Mvc;
using Hospital.Application.Middlewares;

namespace Hospital.API.Middlewares;

public sealed class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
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
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            _logger.LogError(exception, "Unhandled exception for {Method} {Path}",
                context.Request.Method, context.Request.Path);

            var status = exception is NotFoundException
                ? StatusCodes.Status404NotFound
                : exception is ConflictException
                    ? StatusCodes.Status409Conflict
                    : exception is ArgumentException
                    ? StatusCodes.Status400BadRequest
                    : StatusCodes.Status500InternalServerError;
            var detail = status switch
            {
                StatusCodes.Status404NotFound => exception.Message,
                StatusCodes.Status409Conflict => exception.Message,
                StatusCodes.Status400BadRequest => exception.Message,
                _ => "An unexpected error occurred."
            };

            context.Response.Clear();
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = status,
                Title = status == 404 ? "Resource not found" : status == 400 ? "Invalid request" : "Server error",
                Detail = detail,
                Instance = context.Request.Path
            });
        }
    }
}
