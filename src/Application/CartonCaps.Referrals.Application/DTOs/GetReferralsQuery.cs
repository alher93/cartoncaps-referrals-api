public sealed class GetReferralsQuery
{
    public string UserId { get; init; } = default!;
    public string? Status { get; init; }
    public int Limit { get; init; } = 20;
    public int Offset { get; init; } = 0;
}