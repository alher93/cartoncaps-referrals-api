namespace CartonCaps.Referrals.Domain.Exceptions;

public sealed class ReferralNotFoundException : ReferralException
{
    public ReferralNotFoundException(string message)
        : base(ReferralErrorCodes.ReferralNotFound, message)
    {
    }
}