using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Domain.Enums;
using CartonCaps.Referrals.Domain.Exceptions;

public class ValidateSessionUseCase
{
    private readonly IReferralRepository _referralRepository;

    public ValidateSessionUseCase(IReferralRepository referralRepository)
    {
        _referralRepository = referralRepository;
    }

    public async Task<ValidateSessionResponse> ExecuteAsync(string sessionId)
    {
        var referral = await _referralRepository.GetReferralBySessionIdAsync(sessionId);

        if (referral == null)
        {
            throw new ReferralNotFoundException($"No referral found for session ID: {sessionId}");
        }

        if (referral.Status != ReferralStatus.Installed)
        {
            throw new ReferralInvalidStatusException("Referral is not in an installed state.");
        }

        if (referral.ExpiresAt < DateTime.UtcNow)
        {
            referral.MarkAsExpired();
            await _referralRepository.UpdateAsync(referral);

            return new ValidateSessionResponse
            {
                IsValid = false,
                Error = "Referral has expired"
            };
        }

        return new ValidateSessionResponse
        {
            IsValid = true,
            SessionId = referral.SessionId,
            ReferralCode = referral.ReferralCode,
            ExpiresAt = referral.ExpiresAt
        };
    }
}