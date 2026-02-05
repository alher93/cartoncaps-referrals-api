namespace CartonCaps.Referrals.Domain.Exceptions;

public sealed class InvalidQueryParamsException : ReferralException
{
    public InvalidQueryParamsException(string message)
        : base(ReferralErrorCodes.InvalidQueryParams, message)
    {
    }
}