using System;
using Moq;
using Xunit;
using CartonCaps.Referrals.Application.UseCases;
using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Domain.Exceptions;
using CartonCaps.Referrals.Domain.Entities;

namespace CartonCaps.Referrals.Tests.UseCases;

public class CreateReferralUseCaseTests
{
    private readonly Mock<IReferralRepository> _repositoryMock;
    private readonly Mock<IDeepLinkProvider> _deepLinkProviderMock;
    private readonly Mock<IUserProfileService> _userProfileServiceMock;
    private readonly CreateReferralUseCase _useCase;

    public CreateReferralUseCaseTests()
    {
        _repositoryMock = new Mock<IReferralRepository>();
        _deepLinkProviderMock = new Mock<IDeepLinkProvider>();
        _userProfileServiceMock = new Mock<IUserProfileService>();
        _useCase = new CreateReferralUseCase(_repositoryMock.Object, _deepLinkProviderMock.Object, _userProfileServiceMock.Object);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidUser_ShouldCreateReferralSuccessfully()
    {
        // Arrange
        var userId = "user-123";
        var referralCode = "REF-ABC123";
        var deepLink = "https://deeplink.example.com/abc123";

        _userProfileServiceMock
            .Setup(userProfileService => userProfileService.GetReferralCodeAsync(userId))
            .ReturnsAsync(referralCode);

        _repositoryMock
            .Setup(repository => repository.CountCreatedTodayAsync(userId))
            .ReturnsAsync(0);

        _deepLinkProviderMock
            .Setup(deepLinkProvider => deepLinkProvider.GenerateLinkAsync(It.IsAny<string>()))
            .ReturnsAsync(deepLink);

        _repositoryMock
            .Setup(repository => repository.AddAsync(It.IsAny<Referral>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _useCase.ExecuteAsync(userId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(referralCode, result.ReferralCode);
        Assert.Equal(deepLink, result.ReferralLink);
        _repositoryMock.Verify(x => x.AddAsync(It.IsAny<Referral>()), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WithLimitReached_ShouldThrowReferralLimitReachedException()
    {
        // Arrange
        var userId = "user-123";
        var referralCode = "REF-ABC123";

        _userProfileServiceMock
            .Setup(userProfileService => userProfileService.GetReferralCodeAsync(userId))
            .ReturnsAsync(referralCode);

        _repositoryMock
            .Setup(repository => repository.CountCreatedTodayAsync(userId))
            .ReturnsAsync(5);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ReferralLimitReachedException>(
            () => _useCase.ExecuteAsync(userId)
        );

        Assert.NotNull(exception);
        _repositoryMock.Verify(repository => repository.AddAsync(It.IsAny<Referral>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserProfileServiceFails_ShouldThrowExternalServiceException()
    {
        // Arrange
        var userId = "user-123";

        _userProfileServiceMock
            .Setup(userProfileService => userProfileService.GetReferralCodeAsync(userId))
            .ThrowsAsync(new HttpRequestException("Service unavailable"));

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ExternalServiceException>(
            () => _useCase.ExecuteAsync(userId)
        );

        Assert.Contains("External dependency failed.", exception.Message);
        Assert.Contains("UserProfileService", exception.ServiceName);
    }

    [Fact]
    public async Task ExecuteAsync_WhenDeepLinkProviderFails_ShouldThrowExternalServiceException()
    {
        // Arrange
        var userId = "user-123";
        var referralCode = "REF-ABC123";

        _userProfileServiceMock
            .Setup(userProfileService => userProfileService.GetReferralCodeAsync(userId))
            .ReturnsAsync(referralCode);

        _repositoryMock
            .Setup(repository => repository.CountCreatedTodayAsync(userId))
            .ReturnsAsync(0);

        _deepLinkProviderMock
            .Setup(deepLinkProvider => deepLinkProvider.GenerateLinkAsync(It.IsAny<string>()))
            .ThrowsAsync(new HttpRequestException("Vendor error"));

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ExternalServiceException>(
            () => _useCase.ExecuteAsync(userId)
        );

        Assert.Contains("External dependency failed.", exception.Message);
        Assert.Contains("DeepLinkProvider", exception.ServiceName);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldSetExpirationDateTo30Days()
    {
        // Arrange
        var userId = "user-123";
        var referralCode = "REF-ABC123";
        var deepLink = "https://deeplink.example.com/abc123";
        var beforeExecution = DateTime.UtcNow.AddDays(30);

        _userProfileServiceMock
            .Setup(x => x.GetReferralCodeAsync(userId))
            .ReturnsAsync(referralCode);

        _repositoryMock
            .Setup(x => x.CountCreatedTodayAsync(userId))
            .ReturnsAsync(0);

        _deepLinkProviderMock
            .Setup(x => x.GenerateLinkAsync(It.IsAny<string>()))
            .ReturnsAsync(deepLink);

        Referral? capturedReferral = null;
        _repositoryMock
            .Setup(repository => repository.AddAsync(It.IsAny<Referral>()))
            .Callback<Referral>(r => capturedReferral = r)
            .Returns(Task.CompletedTask);

        // Act
        await _useCase.ExecuteAsync(userId);

        // Assert
        Assert.NotNull(capturedReferral);
        Assert.True(capturedReferral.ExpiresAt >= beforeExecution.AddSeconds(-1));
        Assert.True(capturedReferral.ExpiresAt <= beforeExecution.AddSeconds(1));
    }

    [Fact]
    public async Task ExecuteAsync_WithLimitAlmostReached_ShouldAllowOneMoreReferral()
    {
        // Arrange
        var userId = "user-123";
        var referralCode = "REF-ABC123";
        var deepLink = "https://deeplink.example.com/abc123";

        _userProfileServiceMock
            .Setup(userProfileService => userProfileService.GetReferralCodeAsync(userId))
            .ReturnsAsync(referralCode);

        _repositoryMock
            .Setup(repository => repository.CountCreatedTodayAsync(userId))
            .ReturnsAsync(4);

        _deepLinkProviderMock
            .Setup(deepLinkProvider => deepLinkProvider.GenerateLinkAsync(It.IsAny<string>()))
            .ReturnsAsync(deepLink);

        _repositoryMock
            .Setup(repository => repository.AddAsync(It.IsAny<Referral>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _useCase.ExecuteAsync(userId);

        // Assert
        Assert.NotNull(result);
        _repositoryMock.Verify(x => x.AddAsync(It.IsAny<Referral>()), Times.Once);
    }
}
