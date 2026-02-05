using CartonCaps.Referrals.Domain.Enums;
namespace CartonCaps.Referrals.Domain.Entities;

public class Referral
{
    public Guid ReferralId { get; private set; }
    public string ReferrerUserId { get; private set; } = default!;
    public string ReferralCode { get; private set; } = default!;
    public string? SessionId { get; private set; }
    public string? RefereeUserId { get; private set; }
    public string ShareLink { get; private set; } = default!;
    public ReferralStatus Status { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public Referral(Guid referralId, string referrerUserId, string referralCode, string shareLink, DateTime expiresAt)
    {
        ReferralId = referralId;
        ReferrerUserId = referrerUserId;
        ReferralCode = referralCode;
        ShareLink = shareLink;
        Status = ReferralStatus.Pending;
        ExpiresAt = expiresAt;
        CreatedAt = DateTime.UtcNow;
    }

    public void TrackInstallation(string sessionId, DateTime? expiresAt = null)
    {
        SessionId = sessionId;
        Status = ReferralStatus.Installed;
        ExpiresAt = expiresAt ?? DateTime.UtcNow.AddDays(7);
    }

    public void MarkAsExpired()
    {
        Status = ReferralStatus.Expired;
    }

    public void MarkAsFraud()
    {
        Status = ReferralStatus.Fraud;
    }

    public void CompleteReferral(string refereeUserId)
    {
        RefereeUserId = refereeUserId;
        Status = ReferralStatus.Completed;
        CompletedAt = DateTime.UtcNow;
    }
}