using CartonCaps.Referrals.Domain.Entities;

namespace CartonCaps.Referrals.Application.DTOs;

public sealed class ReferralResponse
{
    public Guid ReferralId { get; set; }
    public string ReferrerUserId { get; set; } = default!;
    public string ReferralCode { get; set; } = default!;
    public string? RefereeUserId { get; set; }
    public string ReferralLink { get; set; } = default!;
    public string Status { get; set; } = default!;
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public static ReferralResponse From(Referral referral)
    {
        return new ReferralResponse
        {
            ReferralId = referral.ReferralId,
            ReferrerUserId = referral.ReferrerUserId,
            ReferralCode = referral.ReferralCode,
            RefereeUserId = referral.RefereeUserId,
            ReferralLink = referral.ShareLink,
            Status = referral.Status.ToString(),
            CompletedAt = referral.CompletedAt,
            CreatedAt = referral.CreatedAt,
            ExpiresAt = referral.ExpiresAt
        };
    }
}