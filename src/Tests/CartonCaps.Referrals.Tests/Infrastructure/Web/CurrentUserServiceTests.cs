using Moq;
using Xunit;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using CartonCaps.Referrals.Infrastructure.Web.Auth;

namespace CartonCaps.Referrals.Tests.Infrastructure.Web;

public class CurrentUserServiceTests
{
    [Fact]
    public void UserId_WithNameIdentifierClaim_ShouldReturnUserId()
    {
        // Arrange
        var userId = "user-123";
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, userId) };
        var identity = new ClaimsIdentity(claims);
        var principal = new ClaimsPrincipal(identity);

        var httpContextMock = new Mock<HttpContext>();
        httpContextMock.Setup(httpContext => httpContext.User).Returns(principal);

        var httpContextAccessorMock = new Mock<IHttpContextAccessor>();
        httpContextAccessorMock.Setup(httpContextAccessor => httpContextAccessor.HttpContext).Returns(httpContextMock.Object);

        var service = new CurrentUserService(httpContextAccessorMock.Object);

        // Act
        var result = service.UserId;

        // Assert
        Assert.Equal(userId, result);
    }

    [Fact]
    public void UserId_WithSubClaimWhenNameIdentifierMissing_ShouldReturnUserId()
    {
        // Arrange
        var userId = "user-456";
        var claims = new[] { new Claim("sub", userId) };
        var identity = new ClaimsIdentity(claims);
        var principal = new ClaimsPrincipal(identity);

        var httpContextMock = new Mock<HttpContext>();
        httpContextMock.Setup(httpContext => httpContext.User).Returns(principal);

        var httpContextAccessorMock = new Mock<IHttpContextAccessor>();
        httpContextAccessorMock.Setup(httpContextAccessor => httpContextAccessor.HttpContext).Returns(httpContextMock.Object);

        var service = new CurrentUserService(httpContextAccessorMock.Object);

        // Act
        var result = service.UserId;

        // Assert
        Assert.Equal(userId, result);
    }

    [Fact]
    public void UserId_WithNameIdentifierPriority_ShouldReturnNameIdentifier()
    {
        // Arrange
        var nameIdentifierId = "user-from-nameidentifier";
        var subId = "user-from-sub";
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, nameIdentifierId),
            new Claim("sub", subId)
        };
        var identity = new ClaimsIdentity(claims);
        var principal = new ClaimsPrincipal(identity);

        var httpContextMock = new Mock<HttpContext>();
        httpContextMock.Setup(httpContext => httpContext.User).Returns(principal);

        var httpContextAccessorMock = new Mock<IHttpContextAccessor>();
        httpContextAccessorMock.Setup(httpContextAccessor => httpContextAccessor.HttpContext).Returns(httpContextMock.Object);

        var service = new CurrentUserService(httpContextAccessorMock.Object);

        // Act
        var result = service.UserId;

        // Assert
        Assert.Equal(nameIdentifierId, result);
    }

    [Fact]
    public void UserId_WithMissingClaims_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var identity = new ClaimsIdentity();
        var principal = new ClaimsPrincipal(identity);

        var httpContextMock = new Mock<HttpContext>();
        httpContextMock.Setup(httpContext => httpContext.User).Returns(principal);

        var httpContextAccessorMock = new Mock<IHttpContextAccessor>();
        httpContextAccessorMock.Setup(httpContextAccessor => httpContextAccessor.HttpContext).Returns(httpContextMock.Object);

        var service = new CurrentUserService(httpContextAccessorMock.Object);

        // Act & Assert
        var exception = Assert.Throws<UnauthorizedAccessException>(() => service.UserId);
        Assert.Contains("Missing subject claim", exception.Message);
    }

    [Fact]
    public void UserId_WithNullHttpContext_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var httpContextAccessorMock = new Mock<IHttpContextAccessor>();
        httpContextAccessorMock.Setup(httpContextAccessor => httpContextAccessor.HttpContext).Returns((HttpContext?)null);

        var service = new CurrentUserService(httpContextAccessorMock.Object);

        // Act & Assert
        Assert.Throws<UnauthorizedAccessException>(() => service.UserId);
    }
}
