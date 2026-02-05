using CartonCaps.Referrals.Application.DTOs;
using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Domain.Entities;
using CartonCaps.Referrals.Domain.Exceptions;

namespace CartonCaps.Referrals.Application.UseCases;

public class CreateReferralUseCase
{
    private readonly IReferralRepository _repository;
    private readonly IDeepLinkProvider _deepLinkProvider;
    private readonly IUserProfileService _userProfileService;

    public CreateReferralUseCase(IReferralRepository repository, IDeepLinkProvider deepLinkProvider, IUserProfileService userProfileService)
    {
        _repository = repository;
        _deepLinkProvider = deepLinkProvider;
        _userProfileService = userProfileService;
    }

    public async Task<ReferralShareResponse> ExecuteAsync(string userId)
    {
        string referralCode;

        try
        {
            referralCode = await _userProfileService.GetReferralCodeAsync(userId);
        }
        catch
        {
            throw new ExternalServiceException("UserProfileService");
        }


        int todayCount = await _repository.CountCreatedTodayAsync(userId);

        if (todayCount >= 5)
        {
            throw new ReferralLimitReachedException(TimeSpan.FromDays(1));
        }

        Guid referralId = Guid.NewGuid();

        string link;

        try
        {
            link = await _deepLinkProvider.GenerateLinkAsync(referralId.ToString());
        }
        catch
        {
            throw new ExternalServiceException("DeepLinkProvider");
        }

        DateTime expiredDate = DateTime.UtcNow.AddDays(30);
        Referral referral = new Referral(referralId, userId, referralCode, link, expiredDate);

        await _repository.AddAsync(referral);

        return ReferralShareResponse.From(referral);
    }
}