using CartonCaps.Referrals.Application.Interfaces;
using System.Security.Cryptography;

namespace CartonCaps.Referrals.Infrastructure.DeepLinks;


public class MockDeepLinkProvider : IDeepLinkProvider
{
    public Task<string> GenerateLinkAsync(string referralId)
    {
        string slug = GenerateSlug();
        string link = $"https://cartoncaps.lk/{slug}?referral_id={referralId}";
        return Task.FromResult(link);
    }

    public string GenerateSlug()
    {
        const string chars = "abcdefghijklmnopqrstuvwxyz0123456789";
        var bytes = RandomNumberGenerator.GetBytes(10);

        return new string(bytes
            .Select(b => chars[b % chars.Length])
            .ToArray());
    }

}