namespace CartonCaps.Referrals.Application.DTOs;

public class TrackInstallRequest
{
    public string SessionId { get; set; } = default!;
    public Guid ReferralId { get; set; } = default!;
}