namespace CartonCaps.Referrals.Application.DTOs;

public class TrackInstallResponse
{
    public bool Success { get; set; }
    public string? SessionId { get; set; } = default!;
    public Guid? ReferralId { get; set; }
    public string Message { get; set; } = default!;
    public DateTime ExpiresAt { get; set; } = default!;
}