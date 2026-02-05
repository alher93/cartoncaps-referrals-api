using CartonCaps.Referrals.Domain.Exceptions;
using Microsoft.AspNetCore.Http;

namespace CartonCaps.Referrals.Infrastructure.Web.Middleware;

public sealed class ReferralExceptionMiddleware
{
    private readonly RequestDelegate _next;

    public ReferralExceptionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ReferralException ex)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            await HandleReferralException(context, ex);
        }
    }

    private static async Task HandleReferralException(HttpContext context, ReferralException ex)
    {
        context.Response.ContentType = "application/json";

        var (status, error) = ex.Code switch
        {
            ReferralErrorCodes.InvalidReferralCode => (StatusCodes.Status422UnprocessableEntity, ReferralErrorCodes.InvalidReferralCode),
            ReferralErrorCodes.DailyLimitReached => (StatusCodes.Status429TooManyRequests, ReferralErrorCodes.DailyLimitReached),
            ReferralErrorCodes.ExternalServiceError => (StatusCodes.Status424FailedDependency, ReferralErrorCodes.ExternalServiceError),
            ReferralErrorCodes.InvalidQueryParams => (StatusCodes.Status400BadRequest, ReferralErrorCodes.InvalidQueryParams),
            ReferralErrorCodes.ReferralNotFound => (StatusCodes.Status404NotFound, ReferralErrorCodes.ReferralNotFound),
            ReferralErrorCodes.InvalidStatus => (StatusCodes.Status409Conflict, ReferralErrorCodes.InvalidStatus),
            _ => (StatusCodes.Status500InternalServerError, "INTERNAL_ERROR")
        };

        context.Response.StatusCode = status;

        var payload = new
        {
            error,
            message = ex.Message,
            details = new
            {
                code = ex.Code
            }
        };

        if (ex is ReferralLimitReachedException limitEx)
        {
            context.Response.Headers["Retry-After"] = ((int)limitEx.RetryAfter.TotalSeconds).ToString();
        }

        await context.Response.WriteAsJsonAsync(payload);
    }
}

