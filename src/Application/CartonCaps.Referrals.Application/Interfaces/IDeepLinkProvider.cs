namespace CartonCaps.Referrals.Application.Interfaces;

public interface IDeepLinkProvider
{
    Task<string> GenerateLinkAsync(string referralId);
}