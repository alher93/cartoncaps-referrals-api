public class ValidateSessionResponse
{
    public bool IsValid { get; set; }
    public string? Error { get; set; }
    public string? SessionId { get; set; }
    public string? ReferralCode { get; set; }
    public DateTime? ExpiresAt { get; set; }
}