namespace CartonCaps.Referrals.Domain.Exceptions;

public static class ReferralErrorCodes
{
    public const string InvalidReferralCode = "INVALID_REFERRAL_CODE";
    public const string DailyLimitReached = "DAILY_LIMIT_REACHED";
    public const string ExternalServiceError = "EXTERNAL_SERVICE_ERROR";
    public const string InvalidQueryParams = "INVALID_QUERY_PARAMS";
    public const string ReferralNotFound = "REFERRAL_NOT_FOUND";
    public const string InvalidStatus = "INVALID_STATUS";
}