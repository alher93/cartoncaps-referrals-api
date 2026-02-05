public class CompleteReferralResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = default!;
    public Guid ReferralId { get; set; }
    public DateTime CompletedAt { get; set; }
}