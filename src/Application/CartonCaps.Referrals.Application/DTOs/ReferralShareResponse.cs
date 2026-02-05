using CartonCaps.Referrals.Domain.Entities;

namespace CartonCaps.Referrals.Application.DTOs;

public sealed class ReferralShareResponse
{
    public Guid ReferralId { get; set; }
    public string ReferralCode { get; set; } = default!;
    public string ReferralLink { get; set; } = default!;
    public Share ShareOptions { get; set; } = new Share();
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    public static ReferralShareResponse From(Referral referral)
    {
        return new ReferralShareResponse
        {
            ReferralId = referral.ReferralId,
            ReferralCode = referral.ReferralCode,
            ReferralLink = referral.ShareLink,
            CreatedAt = referral.CreatedAt,
            ExpiresAt = referral.ExpiresAt
        };
    }
}

public sealed class Share
{
    public Email Email { get; set; } = new Email();
    public string message { get; set; } = "Hi! Join me in earning money for our school by using the Carton Caps app. It's an easy way to make the difference. Use the link below to download the Carton Caps app: {{link}}";
}

public sealed class Email
{
    public string Subject { get; set; } = "You're invited to try the Carton Caps app!";
    public string Body { get; set; } = "Hey! <br /> Join me in earning cash for our school using the Carton Caps app. It's an easy way to make the difference. All you have to do is buy Carton Caps participating products (like Cheerios!) and scan your grocery receipt. Carton Caps are worth $10 each and they add up fast! Twice a year, our school receives a check to help pay for whatever we need - equipment, supplies or experiences the kids love! <br /> Download the Carton Caps app here: {{link}}";
}