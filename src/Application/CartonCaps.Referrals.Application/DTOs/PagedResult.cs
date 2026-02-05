public sealed class PagedResult<T>
{
    public int Total { get; init; }
    public IReadOnlyList<T> Items { get; init; } = [];
}