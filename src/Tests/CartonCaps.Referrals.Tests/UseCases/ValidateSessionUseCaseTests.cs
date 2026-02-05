using System;
using Moq;
using Xunit;
using CartonCaps.Referrals.Application.UseCases;
using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Domain.Exceptions;
using CartonCaps.Referrals.Domain.Entities;
using CartonCaps.Referrals.Domain.Enums;

namespace CartonCaps.Referrals.Tests.UseCases;

public class ValidateSessionUseCaseTests
{
    private readonly Mock<IReferralRepository> _repositoryMock;
    private readonly ValidateSessionUseCase _useCase;

    public ValidateSessionUseCaseTests()
    {
        _repositoryMock = new Mock<IReferralRepository>();
        _useCase = new ValidateSessionUseCase(_repositoryMock.Object);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidSession_ShouldReturnValidResponse()
    {
        // Arrange
        var sessionId = "session-123";
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        referral.TrackInstallation(sessionId);

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync(referral);

        // Act
        var result = await _useCase.ExecuteAsync(sessionId);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsValid);
        Assert.Equal(sessionId, result.SessionId);
        Assert.Equal("REF-001", result.ReferralCode);
    }

    [Fact]
    public async Task ExecuteAsync_WithNonExistentSessionId_ShouldThrowReferralNotFoundException()
    {
        // Arrange
        var sessionId = "non-existent";

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync((Referral?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ReferralNotFoundException>(
            () => _useCase.ExecuteAsync(sessionId)
        );

        Assert.Contains(sessionId, exception.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WithPendingStatus_ShouldThrowReferralInvalidStatusException()
    {
        // Arrange
        var sessionId = "session-123";
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        // Status is Pending by default

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync(referral);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ReferralInvalidStatusException>(
            () => _useCase.ExecuteAsync(sessionId)
        );

        Assert.Contains("not in an installed state", exception.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WithExpiredReferral_ShouldReturnInvalidResponse()
    {
        // Arrange
        var sessionId = "session-123";
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow);
        referral.TrackInstallation(sessionId, DateTime.UtcNow.AddDays(-1));

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync(referral);

        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .ReturnsAsync(referral);

        // Act
        var result = await _useCase.ExecuteAsync(sessionId);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.IsValid);
        Assert.Contains("expired", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExecuteAsync_WithExpiredReferral_ShouldMarkAsExpired()
    {
        // Arrange
        var sessionId = "session-123";
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow);
        referral.TrackInstallation(sessionId, DateTime.UtcNow.AddDays(-1));

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync(referral);

        Referral? capturedReferral = null;
        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .Callback<Referral>(r => capturedReferral = r)
            .ReturnsAsync(referral);

        // Act
        await _useCase.ExecuteAsync(sessionId);

        // Assert
        Assert.NotNull(capturedReferral);
        Assert.Equal(ReferralStatus.Expired, capturedReferral.Status);
        _repositoryMock.Verify(repository => repository.UpdateAsync(It.IsAny<Referral>()), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidSession_ShouldReturnCorrectExpiresAt()
    {
        // Arrange
        var sessionId = "session-123";
        var expiresAt = DateTime.UtcNow.AddDays(7);
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        referral.TrackInstallation(sessionId);
        // After TrackInstallation, ExpiresAt is set to 7 days from now

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync(referral);

        // Act
        var result = await _useCase.ExecuteAsync(sessionId);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsValid);
        Assert.True(result.ExpiresAt >= expiresAt.AddSeconds(-2));
        Assert.True(result.ExpiresAt <= expiresAt.AddSeconds(2));
    }
}
