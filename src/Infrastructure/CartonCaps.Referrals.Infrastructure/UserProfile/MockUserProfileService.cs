using CartonCaps.Referrals.Application.Interfaces;
using System.Security.Cryptography;

namespace CartonCaps.Referrals.Infrastructure.UserProfiles;

public class MockUserProfileService : IUserProfileService
{
    public async Task<string> GetReferralCodeAsync(string userId)
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var bytes = RandomNumberGenerator.GetBytes(6);

        var code = new string(bytes
            .Select(b => chars[b % chars.Length])
            .ToArray());

        return code;
    }
}