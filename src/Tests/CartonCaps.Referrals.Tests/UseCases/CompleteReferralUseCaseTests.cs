using System;
using Moq;
using Xunit;
using CartonCaps.Referrals.Application.UseCases;
using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Domain.Exceptions;
using CartonCaps.Referrals.Domain.Entities;
using CartonCaps.Referrals.Domain.Enums;

namespace CartonCaps.Referrals.Tests.UseCases;

public class CompleteReferralUseCaseTests
{
    private readonly Mock<IReferralRepository> _repositoryMock;
    private readonly CompleteReferralUseCase _useCase;

    public CompleteReferralUseCaseTests()
    {
        _repositoryMock = new Mock<IReferralRepository>();
        _useCase = new CompleteReferralUseCase(_repositoryMock.Object);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldCompleteReferralSuccessfully()
    {
        // Arrange
        var sessionId = "session-123";
        var refereeUserId = "referee-user";
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        referral.TrackInstallation(sessionId);

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync(referral);

        _repositoryMock
            .Setup(repository => repository.IsUserAlreadyReferred(refereeUserId))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .ReturnsAsync(referral);

        // Act
        var result = await _useCase.ExecuteAsync(sessionId, refereeUserId);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(referral.ReferralId, result.ReferralId);
        Assert.Contains("successfully", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExecuteAsync_WithNonExistentSessionId_ShouldThrowReferralNotFoundException()
    {
        // Arrange
        var sessionId = "non-existent";
        var refereeUserId = "referee-user";

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync((Referral?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ReferralNotFoundException>(
            () => _useCase.ExecuteAsync(sessionId, refereeUserId)
        );

        Assert.Contains(sessionId, exception.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WithNonInstalledStatus_ShouldThrowReferralInvalidStatusException()
    {
        // Arrange
        var sessionId = "session-123";
        var refereeUserId = "referee-user";
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        // Status is Pending by default

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync(referral);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ReferralInvalidStatusException>(
            () => _useCase.ExecuteAsync(sessionId, refereeUserId)
        );

        Assert.Contains("not in an installed state", exception.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WithExpiredReferral_ShouldReturnFailureResponse()
    {
        // Arrange
        var sessionId = "session-123";
        var refereeUserId = "referee-user";
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow);
        referral.TrackInstallation(sessionId, DateTime.UtcNow.AddDays(-1));

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync(referral);

        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .ReturnsAsync(referral);

        // Act
        var result = await _useCase.ExecuteAsync(sessionId, refereeUserId);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("expired", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExecuteAsync_WithUserAlreadyReferred_ShouldMarkAsFraud()
    {
        // Arrange
        var sessionId = "session-123";
        var refereeUserId = "referee-user";
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        referral.TrackInstallation(sessionId);

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync(referral);

        _repositoryMock
            .Setup(repository => repository.IsUserAlreadyReferred(refereeUserId))
            .ReturnsAsync(true);

        Referral? capturedReferral = null;
        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .Callback<Referral>(r => capturedReferral = r)
            .ReturnsAsync(referral);

        // Act
        var result = await _useCase.ExecuteAsync(sessionId, refereeUserId);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("fraud", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(capturedReferral);
        Assert.Equal(ReferralStatus.Fraud, capturedReferral.Status);
    }

    [Fact]
    public async Task ExecuteAsync_WithReferrerEqualToReferee_ShouldMarkAsFraud()
    {
        // Arrange
        var sessionId = "session-123";
        var userId = "same-user";
        var referral = new Referral(Guid.NewGuid(), userId, "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        referral.TrackInstallation(sessionId);

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync(referral);

        _repositoryMock
            .Setup(repository => repository.IsUserAlreadyReferred(userId))
            .ReturnsAsync(false);

        Referral? capturedReferral = null;
        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .Callback<Referral>(r => capturedReferral = r)
            .ReturnsAsync(referral);

        // Act
        var result = await _useCase.ExecuteAsync(sessionId, userId);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("fraud", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(capturedReferral);
        Assert.Equal(ReferralStatus.Fraud, capturedReferral.Status);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldSetCompletedAt()
    {
        // Arrange
        var sessionId = "session-123";
        var refereeUserId = "referee-user";
        var beforeExecution = DateTime.UtcNow;
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        referral.TrackInstallation(sessionId);

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync(referral);

        _repositoryMock
            .Setup(repository => repository.IsUserAlreadyReferred(refereeUserId))
            .ReturnsAsync(false);

        Referral? capturedReferral = null;
        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .Callback<Referral>(r => capturedReferral = r)
            .ReturnsAsync(referral);

        // Act
        var result = await _useCase.ExecuteAsync(sessionId, refereeUserId);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(capturedReferral);
        Assert.NotNull(capturedReferral.CompletedAt);
        Assert.True(capturedReferral.CompletedAt >= beforeExecution.AddSeconds(-1));
    }

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldChangeStatusToCompleted()
    {
        // Arrange
        var sessionId = "session-123";
        var refereeUserId = "referee-user";
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        referral.TrackInstallation(sessionId);

        _repositoryMock
            .Setup(repository => repository.GetReferralBySessionIdAsync(sessionId))
            .ReturnsAsync(referral);

        _repositoryMock
            .Setup(repository => repository.IsUserAlreadyReferred(refereeUserId))
            .ReturnsAsync(false);

        Referral? capturedReferral = null;
        _repositoryMock
            .Setup(repository => repository.UpdateAsync(It.IsAny<Referral>()))
            .Callback<Referral>(r => capturedReferral = r)
            .ReturnsAsync(referral);

        // Act
        await _useCase.ExecuteAsync(sessionId, refereeUserId);

        // Assert
        Assert.NotNull(capturedReferral);
        Assert.Equal(ReferralStatus.Completed, capturedReferral.Status);
    }
}
