namespace CartonCaps.Referrals.Domain.Exceptions;

public sealed class ReferralInvalidStatusException : ReferralException
{
    public ReferralInvalidStatusException(string message)
        : base(ReferralErrorCodes.InvalidStatus, message)
    {
    }
}