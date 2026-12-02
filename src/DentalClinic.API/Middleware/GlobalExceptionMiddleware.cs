using System.Diagnostics;
using DentalClinic.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.API.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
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
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        if (exception is ValidationException validationEx)
        {
            var errors = validationEx.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

            var validationProblem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Failed",
                Detail = "One or more validation errors occurred.",
                Instance = context.Request.Path
            };
            validationProblem.Extensions["traceId"] = traceId;

            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(validationProblem, options: null, contentType: "application/problem+json");
            return;
        }

        var (status, title, detail) = exception switch
        {
            NotFoundException nf => (StatusCodes.Status404NotFound, "Resource Not Found", nf.Message),
            ConflictException cf => (StatusCodes.Status409Conflict, "Conflict", cf.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Concurrency Conflict", "The record was modified by another request. Please refresh and retry."),
            ForbiddenAccessException fa => (StatusCodes.Status403Forbidden, "Forbidden", fa.Message),
            UnauthorizedAccessException ua => (StatusCodes.Status401Unauthorized, "Unauthorized", ua.Message),
            BusinessRuleException br when br.Code == "account_locked" => (StatusCodes.Status423Locked, "Account Locked", br.Message),
            BusinessRuleException br => (StatusCodes.Status422UnprocessableEntity, "Business Rule Violation", br.Message),
            _ => (StatusCodes.Status500InternalServerError, "Internal Server Error", _env.IsDevelopment() ? exception.Message : "An unexpected error occurred.")
        };

        if (status >= 500)
        {
            _logger.LogError(exception, "Unhandled exception while processing {Method} {Path}. TraceId={TraceId}",
                context.Request.Method, context.Request.Path, traceId);
        }
        else
        {
            _logger.LogWarning("Request rejected with {StatusCode} ({Title}) on {Method} {Path}. TraceId={TraceId}",
                status, title, context.Request.Method, context.Request.Path, traceId);
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = traceId;

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
    }
}
