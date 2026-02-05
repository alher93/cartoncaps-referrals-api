namespace CartonCaps.Referrals.Application.Interfaces;

public interface IUserProfileService
{
    Task<string> GetReferralCodeAsync(string userId);
}