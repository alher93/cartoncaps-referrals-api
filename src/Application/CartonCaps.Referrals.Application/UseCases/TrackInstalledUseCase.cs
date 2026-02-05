using CartonCaps.Referrals.Application.DTOs;
using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Domain.Exceptions;
using CartonCaps.Referrals.Domain.Entities;
using CartonCaps.Referrals.Domain.Enums;

namespace CartonCaps.Referrals.Application.UseCases;

public class TrackInstalledUseCase
{
    private readonly IReferralRepository _repository;

    public TrackInstalledUseCase(IReferralRepository repository)
    {
        _repository = repository;
    }

    public async Task<TrackInstallResponse> ExecuteAsync(TrackInstallRequest request)
    {
        Referral? referral = await _repository.GetByIdAsync(request.ReferralId);

        if (referral == null)
        {
            throw new ReferralNotFoundException($"Referral with ID {request.ReferralId} not found.");
        }

        if (referral.Status != ReferralStatus.Pending)
        {
            throw new ReferralInvalidStatusException("Referral is not in a pending state.");
        }

        bool sessionIdExists = await _repository.SessionIdExistsAsync(request.SessionId);

        if (sessionIdExists)
        {
            referral.MarkAsFraud();
            await _repository.UpdateAsync(referral);

            return new TrackInstallResponse
            {
                Success = false,
                SessionId = request.SessionId,
                Message = "Session ID has already been used, marked as fraud",
                ReferralId = null
            };
        }

        if (referral.ExpiresAt < DateTime.UtcNow)
        {
            referral.MarkAsExpired();
            await _repository.UpdateAsync(referral);

            return new TrackInstallResponse
            {
                Success = false,
                SessionId = null,
                Message = "Referral has expired",
                ReferralId = null
            };
        }

        referral.TrackInstallation(request.SessionId);
        await _repository.UpdateAsync(referral);

        var response = new TrackInstallResponse
        {
            Success = true,
            SessionId = referral.SessionId,
            Message = "Installation tracked successfully",
            ReferralId = referral.ReferralId,
            ExpiresAt = referral.ExpiresAt
        };

        return response;
    }
}