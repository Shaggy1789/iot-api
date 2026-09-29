using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using SIGMA_TI_API.Application.DTOs.Common;
using System.Text.Json;

namespace SIGMA_TI_API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
            _logger.LogError(ex, "An unexpected error occurred: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var statusCode = exception switch
        {
            SIGMA_TI_API.Domain.Exceptions.NotFoundException => StatusCodes.Status404NotFound,
            SIGMA_TI_API.Domain.Exceptions.ConflictException => StatusCodes.Status409Conflict,
            SIGMA_TI_API.Domain.Exceptions.ValidationException => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status500InternalServerError
        };

        var isUnexpected = exception is not SIGMA_TI_API.Domain.Exceptions.DomainException;

        var errorResponse = new ErrorDetail
        {
            StatusCode = statusCode,
            // Unexpected exceptions can carry connection strings, SQL fragments or
            // file paths, so only the real message reaches the client; the full
            // exception is already logged by the caller.
            Message = isUnexpected ? "An unexpected error occurred." : exception.Message,
            ErrorCode = exception switch
            {
                SIGMA_TI_API.Domain.Exceptions.DomainException de => de.ErrorCode,
                _ => "INTERNAL_ERROR"
            },
            Detail = context.Request.Path
        };

        var json = JsonSerializer.Serialize(errorResponse);
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsync(json);
    }
}
