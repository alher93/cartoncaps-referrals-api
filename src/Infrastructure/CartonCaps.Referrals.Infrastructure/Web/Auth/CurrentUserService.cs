using System.Security.Claims;
using CartonCaps.Referrals.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace CartonCaps.Referrals.Infrastructure.Web.Auth;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string UserId =>
        _httpContextAccessor.HttpContext?.User
            ?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? _httpContextAccessor.HttpContext?.User
            ?.FindFirstValue("sub")
        ?? throw new UnauthorizedAccessException("Missing subject claim");
}