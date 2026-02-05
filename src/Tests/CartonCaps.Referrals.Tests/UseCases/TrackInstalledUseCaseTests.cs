using System;
using Moq;
using Xunit;
using CartonCaps.Referrals.Application.UseCases;
using CartonCaps.Referrals.Application.DTOs;
using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Domain.Exceptions;
using CartonCaps.Referrals.Domain.Entities;
using CartonCaps.Referrals.Domain.Enums;

namespace CartonCaps.Referrals.Tests.UseCases;

public class TrackInstalledUseCaseTests
{
    private readonly Mock<IReferralRepository> _repositoryMock;
    private readonly TrackInstalledUseCase _useCase;

    public TrackInstalledUseCaseTests()
    {
        _repositoryMock = new Mock<IReferralRepository>();
        _useCase = new TrackInstalledUseCase(_repositoryMock.Object);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldTrackInstallationSuccessfully()
    {
        // Arrange
        var referralId = Guid.NewGuid();
        var sessionId = "session-123";
        var request = new TrackInstallRequest { ReferralId = referralId, SessionId = sessionId };

        var referral = new Referral(referralId, "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(referralId))
            .ReturnsAsync(referral);

        _repositoryMock
            .Setup(repository => repository.SessionIdExistsAsync(sessionId))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .ReturnsAsync(referral);

        // Act
        var result = await _useCase.ExecuteAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(sessionId, result.SessionId);
        Assert.Equal(referralId, result.ReferralId);
    }

    [Fact]
    public async Task ExecuteAsync_WithNonExistentReferral_ShouldThrowReferralNotFoundException()
    {
        // Arrange
        var referralId = Guid.NewGuid();
        var sessionId = "session-123";
        var request = new TrackInstallRequest { ReferralId = referralId, SessionId = sessionId };

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(referralId))
            .ReturnsAsync((Referral?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ReferralNotFoundException>(
            () => _useCase.ExecuteAsync(request)
        );

        Assert.Contains(referralId.ToString(), exception.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WithNonPendingStatus_ShouldThrowReferralInvalidStatusException()
    {
        // Arrange
        var referralId = Guid.NewGuid();
        var sessionId = "session-123";
        var request = new TrackInstallRequest { ReferralId = referralId, SessionId = sessionId };

        var referral = new Referral(referralId, "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        referral.TrackInstallation("old-session");

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(referralId))
            .ReturnsAsync(referral);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ReferralInvalidStatusException>(
            () => _useCase.ExecuteAsync(request)
        );

        Assert.Contains("not in a pending state", exception.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WithDuplicateSessionId_ShouldMarkAsFraud()
    {
        // Arrange
        var referralId = Guid.NewGuid();
        var sessionId = "session-123";
        var request = new TrackInstallRequest { ReferralId = referralId, SessionId = sessionId };

        var referral = new Referral(referralId, "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(referralId))
            .ReturnsAsync(referral);

        _repositoryMock
            .Setup(repository => repository.SessionIdExistsAsync(sessionId))
            .ReturnsAsync(true);

        Referral? capturedReferral = null;
        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .Callback<Referral>(r => capturedReferral = r)
            .ReturnsAsync(referral);

        // Act
        var result = await _useCase.ExecuteAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("fraud", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(capturedReferral);
        Assert.Equal(ReferralStatus.Fraud, capturedReferral.Status);
    }

    [Fact]
    public async Task ExecuteAsync_WithExpiredReferral_ShouldMarkAsExpired()
    {
        // Arrange
        var referralId = Guid.NewGuid();
        var sessionId = "session-123";
        var request = new TrackInstallRequest { ReferralId = referralId, SessionId = sessionId };

        var referral = new Referral(referralId, "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddSeconds(-1));

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(referralId))
            .ReturnsAsync(referral);

        _repositoryMock
            .Setup(repository => repository.SessionIdExistsAsync(sessionId))
            .ReturnsAsync(false);

        Referral? capturedReferral = null;
        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .Callback<Referral>(r => capturedReferral = r)
            .ReturnsAsync(referral);

        // Act
        var result = await _useCase.ExecuteAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("expired", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(capturedReferral);
        Assert.Equal(ReferralStatus.Expired, capturedReferral.Status);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldUpdateExpirationTo7Days()
    {
        // Arrange
        var referralId = Guid.NewGuid();
        var sessionId = "session-123";
        var request = new TrackInstallRequest { ReferralId = referralId, SessionId = sessionId };
        var beforeExecution = DateTime.UtcNow.AddDays(7);

        var referral = new Referral(referralId, "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(referralId))
            .ReturnsAsync(referral);

        _repositoryMock
            .Setup(repository => repository.SessionIdExistsAsync(sessionId))
            .ReturnsAsync(false);

        Referral? capturedReferral = null;
        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .Callback<Referral>(r => capturedReferral = r)
            .ReturnsAsync(referral);

        // Act
        await _useCase.ExecuteAsync(request);

        // Assert
        Assert.NotNull(capturedReferral);
        Assert.True(capturedReferral.ExpiresAt >= beforeExecution.AddSeconds(-1));
        Assert.True(capturedReferral.ExpiresAt <= beforeExecution.AddSeconds(1));
    }

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldChangeStatusToInstalled()
    {
        // Arrange
        var referralId = Guid.NewGuid();
        var sessionId = "session-123";
        var request = new TrackInstallRequest { ReferralId = referralId, SessionId = sessionId };

        var referral = new Referral(referralId, "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(referralId))
            .ReturnsAsync(referral);

        _repositoryMock
            .Setup(repository => repository.SessionIdExistsAsync(sessionId))
            .ReturnsAsync(false);

        Referral? capturedReferral = null;
        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .Callback<Referral>(r => capturedReferral = r)
            .ReturnsAsync(referral);

        // Act
        await _useCase.ExecuteAsync(request);

        // Assert
        Assert.NotNull(capturedReferral);
        Assert.Equal(ReferralStatus.Installed, capturedReferral.Status);
    }
}
