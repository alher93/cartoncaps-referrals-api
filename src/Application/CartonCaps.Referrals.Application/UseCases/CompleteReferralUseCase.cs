using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Domain.Enums;
using CartonCaps.Referrals.Domain.Exceptions;

public class CompleteReferralUseCase
{
    private readonly IReferralRepository _referralRepository;

    public CompleteReferralUseCase(IReferralRepository referralRepository)
    {
        _referralRepository = referralRepository;
    }

    public async Task<CompleteReferralResponse> ExecuteAsync(string sessionId, string refereeUserId)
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

            return new CompleteReferralResponse
            {
                Success = false,
                Message = "Referral has expired",
                ReferralId = referral.ReferralId
            };

        }

        bool alreadyReferred = await _referralRepository.IsUserAlreadyReferred(refereeUserId);

        if (alreadyReferred)
        {
            referral.MarkAsFraud();
            await _referralRepository.UpdateAsync(referral);

            return new CompleteReferralResponse
            {
                Success = false,
                Message = "User has already been referred, marked as fraud",
                ReferralId = referral.ReferralId
            };
        }

        if (referral.ReferrerUserId == refereeUserId)
        {
            referral.MarkAsFraud();
            await _referralRepository.UpdateAsync(referral);

            return new CompleteReferralResponse
            {
                Success = false,
                Message = "Referrer and referee cannot be the same user, marked as fraud",
                ReferralId = referral.ReferralId
            };
        }

        referral.CompleteReferral(refereeUserId);
        await _referralRepository.UpdateAsync(referral);

        return new CompleteReferralResponse
        {
            Success = true,
            Message = "Referral completed successfully",
            ReferralId = referral.ReferralId,
            CompletedAt = referral.CompletedAt ?? DateTime.UtcNow,
        };
    }
}