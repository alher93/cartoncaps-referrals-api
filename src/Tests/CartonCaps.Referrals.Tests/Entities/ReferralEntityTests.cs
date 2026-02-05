using Xunit;
using CartonCaps.Referrals.Domain.Entities;
using CartonCaps.Referrals.Domain.Enums;

namespace CartonCaps.Referrals.Tests.Entities;

public class ReferralEntityTests
{
    [Fact]
    public void Constructor_ShouldInitializeReferralWithCorrectValues()
    {
        // Arrange
        var referralId = Guid.NewGuid();
        var referrerUserId = "referrer-1";
        var referralCode = "REF-001";
        var shareLink = "https://deeplink.example.com/abc123";
        var expiresAt = DateTime.UtcNow.AddDays(30);

        // Act
        var referral = new Referral(referralId, referrerUserId, referralCode, shareLink, expiresAt);

        // Assert
        Assert.Equal(referralId, referral.ReferralId);
        Assert.Equal(referrerUserId, referral.ReferrerUserId);
        Assert.Equal(referralCode, referral.ReferralCode);
        Assert.Equal(shareLink, referral.ShareLink);
        Assert.Equal(expiresAt, referral.ExpiresAt);
        Assert.Equal(ReferralStatus.Pending, referral.Status);
    }

    [Fact]
    public void Constructor_ShouldSetCreatedAtToCurrentTime()
    {
        // Arrange
        var beforeCreation = DateTime.UtcNow;
        var referralId = Guid.NewGuid();

        // Act
        var referral = new Referral(referralId, "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        var afterCreation = DateTime.UtcNow;

        // Assert
        Assert.True(referral.CreatedAt >= beforeCreation);
        Assert.True(referral.CreatedAt <= afterCreation);
    }

    [Fact]
    public void TrackInstallation_ShouldChangeStatusToInstalled()
    {
        // Arrange
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        var sessionId = "session-123";

        // Act
        referral.TrackInstallation(sessionId);

        // Assert
        Assert.Equal(ReferralStatus.Installed, referral.Status);
    }

    [Fact]
    public void TrackInstallation_ShouldSetSessionId()
    {
        // Arrange
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        var sessionId = "session-123";

        // Act
        referral.TrackInstallation(sessionId);

        // Assert
        Assert.Equal(sessionId, referral.SessionId);
    }

    [Fact]
    public void TrackInstallation_ShouldUpdateExpirationTo7Days()
    {
        // Arrange
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        var beforeExecution = DateTime.UtcNow.AddDays(7);

        // Act
        referral.TrackInstallation("session-123");

        // Assert
        Assert.True(referral.ExpiresAt >= beforeExecution.AddSeconds(-1));
        Assert.True(referral.ExpiresAt <= beforeExecution.AddSeconds(1));
    }

    [Fact]
    public void MarkAsExpired_ShouldChangeStatusToExpired()
    {
        // Arrange
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));

        // Act
        referral.MarkAsExpired();

        // Assert
        Assert.Equal(ReferralStatus.Expired, referral.Status);
    }

    [Fact]
    public void MarkAsFraud_ShouldChangeStatusToFraud()
    {
        // Arrange
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));

        // Act
        referral.MarkAsFraud();

        // Assert
        Assert.Equal(ReferralStatus.Fraud, referral.Status);
    }

    [Fact]
    public void CompleteReferral_ShouldChangeStatusToCompleted()
    {
        // Arrange
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        var refereeUserId = "referee-1";

        // Act
        referral.CompleteReferral(refereeUserId);

        // Assert
        Assert.Equal(ReferralStatus.Completed, referral.Status);
    }

    [Fact]
    public void CompleteReferral_ShouldSetRefereeUserId()
    {
        // Arrange
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        var refereeUserId = "referee-1";

        // Act
        referral.CompleteReferral(refereeUserId);

        // Assert
        Assert.Equal(refereeUserId, referral.RefereeUserId);
    }

    [Fact]
    public void CompleteReferral_ShouldSetCompletedAt()
    {
        // Arrange
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));
        var beforeCompletion = DateTime.UtcNow;

        // Act
        referral.CompleteReferral("referee-1");
        var afterCompletion = DateTime.UtcNow;

        // Assert
        Assert.NotNull(referral.CompletedAt);
        Assert.True(referral.CompletedAt >= beforeCompletion);
        Assert.True(referral.CompletedAt <= afterCompletion);
    }

    [Fact]
    public void Constructor_ShouldNotSetRefereeUserIdAndSessionId()
    {
        // Arrange & Act
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));

        // Assert
        Assert.Null(referral.RefereeUserId);
        Assert.Null(referral.SessionId);
    }

    [Fact]
    public void Constructor_ShouldNotSetCompletedAt()
    {
        // Arrange & Act
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));

        // Assert
        Assert.Null(referral.CompletedAt);
    }

    [Fact]
    public void MultipleStateTransitions_ShouldWorkCorrectly()
    {
        // Arrange
        var referral = new Referral(Guid.NewGuid(), "referrer-1", "REF-001", "https://link.com", DateTime.UtcNow.AddDays(30));

        // Act - Pending -> Installed
        referral.TrackInstallation("session-123");
        Assert.Equal(ReferralStatus.Installed, referral.Status);

        // Act - Installed -> Completed
        referral.CompleteReferral("referee-1");
        Assert.Equal(ReferralStatus.Completed, referral.Status);

        // Assert
        Assert.NotNull(referral.SessionId);
        Assert.NotNull(referral.RefereeUserId);
        Assert.NotNull(referral.CompletedAt);
    }
}
