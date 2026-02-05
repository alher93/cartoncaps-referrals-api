using CartonCaps.Referrals.Domain.Entities;

namespace CartonCaps.Referrals.Domain.Exceptions;

public class ReferralLimitReachedException : ReferralException
{
    public TimeSpan RetryAfter { get; }

    public ReferralLimitReachedException(TimeSpan retryAfter)
        : base(ReferralErrorCodes.DailyLimitReached, "Referral creation limit reached.")
    {
        RetryAfter = retryAfter;
    }
}