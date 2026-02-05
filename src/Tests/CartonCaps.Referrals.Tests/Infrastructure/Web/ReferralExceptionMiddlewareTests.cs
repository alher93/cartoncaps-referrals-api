using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Xunit;
using Moq;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using CartonCaps.Referrals.Domain.Exceptions;
using CartonCaps.Referrals.Infrastructure.Web.Middleware;
using System.Text.Json;
using System.Net;

namespace CartonCaps.Referrals.Tests.Infrastructure.Web;

public class ReferralExceptionMiddlewareTests
{
    [Fact]
    public async Task Invoke_WithNoException_ShouldCallNext()
    {
        // Arrange
        var contextMock = new Mock<HttpContext>();
        var nextCalled = false;

        RequestDelegate next = async ctx =>
        {
            nextCalled = true;
            await Task.CompletedTask;
        };

        var middleware = new ReferralExceptionMiddleware(next);

        // Act
        await middleware.Invoke(contextMock.Object);

        // Assert
        Assert.True(nextCalled);
    }

    [Fact]
    public async Task Invoke_WithReferralNotFoundException_ShouldReturn404()
    {
        RequestDelegate next = async ctx =>
        {
            await Task.CompletedTask;
            throw new ReferralNotFoundException("Referral not found");
        };

        var responseObj = await TestExceptionMiddleware(next, HttpStatusCode.NotFound);

        // Assert
        Assert.Equal("REFERRAL_NOT_FOUND", responseObj["error"]?.ToString());
        Assert.Equal("Referral not found", responseObj["message"]?.ToString());
    }

    [Fact]
    public async Task Invoke_WithReferralLimitReachedException_ShouldReturn429()
    {

        RequestDelegate next = async ctx =>
        {
            await Task.CompletedTask;
            throw new ReferralLimitReachedException(TimeSpan.FromHours(1));
        };

        var responseObj = await TestExceptionMiddleware(next, HttpStatusCode.TooManyRequests);

        // Assert
        Assert.Equal("DAILY_LIMIT_REACHED", responseObj["error"]?.ToString());
        Assert.Equal("Referral creation limit reached.", responseObj["message"]?.ToString());
    }

    [Fact]
    public async Task Invoke_WithInvalidQueryParamsException_ShouldReturn400()
    {
        RequestDelegate next = async ctx =>
        {
            await Task.CompletedTask;
            throw new InvalidQueryParamsException("Invalid params");
        };

        var responseObj = await TestExceptionMiddleware(next, HttpStatusCode.BadRequest);

        // Assert
        Assert.Equal("INVALID_QUERY_PARAMS", responseObj["error"]?.ToString());
        Assert.Equal("Invalid params", responseObj["message"]?.ToString());
    }

    [Fact]
    public async Task Invoke_WithReferralInvalidStatusException_ShouldReturn409()
    {
        RequestDelegate next = async ctx =>
        {
            await Task.CompletedTask;
            throw new ReferralInvalidStatusException("Invalid status");
        };

        var responseObj = await TestExceptionMiddleware(next, HttpStatusCode.Conflict);

        // Assert
        Assert.Equal("INVALID_STATUS", responseObj["error"]?.ToString());
        Assert.Equal("Invalid status", responseObj["message"]?.ToString());
    }

    [Fact]
    public async Task Invoke_WithExternalServiceException_ShouldReturn424()
    {
        RequestDelegate next = async ctx =>
        {
            await Task.CompletedTask;
            throw new ExternalServiceException("External service failed");
        };

        var responseObj = await TestExceptionMiddleware(next, HttpStatusCode.FailedDependency);

        // Assert
        Assert.Equal("EXTERNAL_SERVICE_ERROR", responseObj["error"]?.ToString());
        Assert.Equal("External dependency failed.", responseObj["message"]?.ToString());
    }

    [Fact]
    public async Task Invoke_WithReferralLimitReachedException_ShouldSetRetryAfterHeader()
    {
        // Arrange
        var retryAfterSeconds = 3600;
        var context = new DefaultHttpContext();
        context.RequestServices = new ServiceCollection()
            .AddSingleton(new JsonSerializerOptions())
            .BuildServiceProvider();

        RequestDelegate next = async ctx =>
        {
            throw new ReferralLimitReachedException(TimeSpan.FromSeconds(retryAfterSeconds));
        };

        var middleware = new ReferralExceptionMiddleware(next);

        // Act
        await middleware.Invoke(context);

        // Assert
        Assert.True(context.Response.Headers.ContainsKey("Retry-After"));
        Assert.Equal(retryAfterSeconds.ToString(), context.Response.Headers["Retry-After"].ToString());
    }

    [Fact]
    public async Task Invoke_WhenResponseAlreadyStarted_ShouldRethrowException()
    {
        // Arrange
        var contextMock = new Mock<HttpContext>();
        var responseMock = new Mock<HttpResponse>();

        contextMock.Setup(context => context.Response).Returns(responseMock.Object);
        responseMock.Setup(response => response.HasStarted).Returns(true);

        var exception = new ReferralNotFoundException("Test");

        RequestDelegate next = async ctx =>
        {
            throw exception;
        };

        var middleware = new ReferralExceptionMiddleware(next);

        // Act & Assert
        await Assert.ThrowsAsync<ReferralNotFoundException>(() => middleware.Invoke(contextMock.Object));
    }

    [Fact]
    public async Task Invoke_WithNonReferralException_ShouldNotBeHandled()
    {
        // Arrange
        var contextMock = new Mock<HttpContext>();

        RequestDelegate next = async ctx =>
        {
            throw new InvalidOperationException("Not a referral exception");
        };

        var middleware = new ReferralExceptionMiddleware(next);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.Invoke(contextMock.Object));
    }

    private async Task<Dictionary<string, object>> TestExceptionMiddleware(RequestDelegate next, HttpStatusCode expectedStatusCode)
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.RequestServices = new ServiceCollection()
            .AddSingleton(new JsonSerializerOptions())
            .BuildServiceProvider();

        var responseStream = new MemoryStream();
        context.Response.Body = responseStream;

        var middleware = new ReferralExceptionMiddleware(next);

        // Act
        await middleware.Invoke(context);

        responseStream.Position = 0;
        var reader = new StreamReader(responseStream);
        var responseBody = await reader.ReadToEndAsync();

        var responseObj = JsonSerializer.Deserialize<Dictionary<string, object>>(responseBody);

        // Assert
        Assert.NotNull(responseObj);
        Assert.Contains("application/json", context.Response.ContentType);
        Assert.Equal(expectedStatusCode, (HttpStatusCode)context.Response.StatusCode);

        return responseObj;
    }

}
