using System.Text.Json;
using Claims.Application.Common.Exceptions;
using Claims.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Claims.API.Middleware;

/// <summary>Maps application and domain failures to RFC 7807 problem responses.</summary>
public sealed class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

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
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            await WriteProblemAsync(context, exception);
        }
    }

    private async Task WriteProblemAsync(HttpContext context, Exception exception)
    {
        var (status, title, detail) = exception switch
        {
            ValidationException validation => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "One or more validation errors occurred."),

            ValidationFailedException validation => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                validation.Message),

            AuthenticationFailedException auth => (
                StatusCodes.Status401Unauthorized,
                "Authentication failed",
                auth.Message),

            ForbiddenException forbidden => (
                StatusCodes.Status403Forbidden,
                "Forbidden",
                forbidden.Message),

            NotFoundException notFound => (
                StatusCodes.Status404NotFound,
                "Not found",
                notFound.Message),

            ConflictException conflict => (
                StatusCodes.Status409Conflict,
                "Conflict",
                conflict.Message),

            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Concurrency conflict",
                "The claim was modified by another user. Reload the claim and try again."),

            DomainException domain => (
                StatusCodes.Status400BadRequest,
                "Business rule violated",
                domain.Message),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Unexpected error",
                "An unexpected error occurred. Quote the trace id when contacting support.")
        };

        if (status >= 500)
        {
            _logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogInformation("Request failed with {Status}: {Message}", status, exception.Message);
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path,
            Type = $"https://httpstatuses.io/{status}"
        };

        problem.Extensions["traceId"] = context.TraceIdentifier;

        switch (exception)
        {
            case ValidationException validation:
                problem.Extensions["errors"] = validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
                break;
            case ValidationFailedException validation:
                problem.Extensions["errors"] = validation.Errors;
                break;
        }

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }
}
