using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Api.Middleware
{

    public sealed class GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var (statusCode, title, detail) = exception switch
            {
                ConflictException conflictEx => (
                    StatusCodes.Status409Conflict,
                    "Conflict",
                    conflictEx.Message),

                DomainException domainEx => (
                    StatusCodes.Status400BadRequest,
                    "Domain Rule Violation",
                    domainEx.Message),

                ArgumentException argEx => (
                    StatusCodes.Status400BadRequest,
                    "Invalid Argument",
                    argEx.Message),

                ValidationException validationEx => (
                    StatusCodes.Status400BadRequest,
                    "Validation Failed",
                    validationEx.Message),

                _ => (
                    StatusCodes.Status500InternalServerError,
                    "An unexpected error occurred",
                    "Please contact support if the problem persists.")
            };

            if (statusCode >= 500)
                logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                    httpContext.Request.Method, httpContext.Request.Path);
            else
                logger.LogWarning(exception, "Handled client/domain error ({StatusCode}) on {Method} {Path}",
                    statusCode, httpContext.Request.Method, httpContext.Request.Path);

            httpContext.Response.StatusCode = statusCode;

            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = new ProblemDetails
                {
                    Status = statusCode,
                    Title = title,
                    Detail = detail,
                    Instance = httpContext.Request.Path,
                    Extensions = exception is ValidationException validationException
                        ? new Dictionary<string, object?>
                        {
                            ["errors"] = validationException.Errors
                                .GroupBy(error => error.PropertyName)
                                .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray())
                        }
                        : new Dictionary<string, object?>()
                }
            });
        }
    }
}
