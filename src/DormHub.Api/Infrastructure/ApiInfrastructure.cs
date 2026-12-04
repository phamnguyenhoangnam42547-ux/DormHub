using System.Security.Claims;
using DormHub.Application.Services;
using DormHub.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Infrastructure;

/// <summary>Maps domain exceptions to HTTP problem responses so controllers stay thin.</summary>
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
            var (status, title) = ex switch
            {
                BusinessRuleException => (StatusCodes.Status409Conflict, "Business rule violation"),
                NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
                AuthenticationFailedException => (StatusCodes.Status401Unauthorized, "Authentication failed"),
                ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
                _ => (StatusCodes.Status500InternalServerError, "Unexpected error")
            };

            if (status == StatusCodes.Status500InternalServerError)
                _logger.LogError(ex, "Unhandled exception");

            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = status == 500 ? "An unexpected error occurred." : ex.Message
            });
        }
    }
}

public static class ClaimsExtensions
{
    /// <summary>Student id of the caller when the caller is a student; null for staff.</summary>
    public static Guid? StudentId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue("studentId"), out var id) ? id : null;
}

/// <summary>Marks contracts past their end date as Expired once an hour.</summary>
public class ContractExpiryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ContractExpiryWorker> _logger;

    public ContractExpiryWorker(IServiceScopeFactory scopes, ILogger<ContractExpiryWorker> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var count = await scope.ServiceProvider.GetRequiredService<ContractService>()
                    .ExpireOverdueAsync(stoppingToken);
                if (count > 0) _logger.LogInformation("Expired {Count} overdue contracts.", count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Contract expiry run failed.");
            }
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }
}
