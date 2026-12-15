using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupplyGrid360.Domain.Exceptions;

namespace SupplyGrid360.Api.ExceptionHandling;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail, errorCode) = exception switch
        {
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Concurrency Conflict",
                "The resource was modified by another concurrent operation. Retrieve the latest state and retry.",
                "concurrency_conflict"),

            EntityNotFoundException notFound => (
                StatusCodes.Status404NotFound,
                "Resource Not Found",
                notFound.Message,
                notFound.ErrorCode),

            DuplicateEntityException duplicate => (
                StatusCodes.Status409Conflict,
                "Duplicate Resource",
                duplicate.Message,
                duplicate.ErrorCode),

            InsufficientStockException insufficient => (
                StatusCodes.Status409Conflict,
                "Insufficient Available Stock",
                insufficient.Message,
                insufficient.ErrorCode),

            InvalidStateTransitionException invalidTransition => (
                StatusCodes.Status409Conflict,
                "Invalid State Transition",
                invalidTransition.Message,
                invalidTransition.ErrorCode),

            DomainException domainEx => (
                StatusCodes.Status400BadRequest,
                "Domain Validation Error",
                domainEx.Message,
                domainEx.ErrorCode),

            UnauthorizedAccessException unauthorized => (
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                unauthorized.Message,
                "unauthorized"),

            BadHttpRequestException badRequest => (
                StatusCodes.Status400BadRequest,
                "Bad Request",
                badRequest.Message,
                "bad_request"),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                _environment.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred while processing your request.",
                "internal_error")
        };

        if (statusCode >= 500)
        {
            _logger.LogError(exception, "Unhandled exception occurred for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning("Handled {ExceptionType} ({StatusCode}) for {Method} {Path}: {Message}",
                exception.GetType().Name, statusCode, httpContext.Request.Method, httpContext.Request.Path, exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["errorCode"] = errorCode;
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        if (exception is InsufficientStockException stockEx)
        {
            problemDetails.Extensions["availableQuantity"] = stockEx.AvailableQuantity;
            problemDetails.Extensions["requestedQuantity"] = stockEx.RequestedQuantity;
        }

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}
