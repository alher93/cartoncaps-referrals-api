using CartonCaps.Referrals.Infrastructure.Web.Middleware;
using Microsoft.AspNetCore.Builder;

namespace CartonCaps.Referrals.Infrastructure.Web.Extensions;

public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UseReferralExceptionHandling(this IApplicationBuilder app)
    {
        return app.UseMiddleware<ReferralExceptionMiddleware>();
    }
}