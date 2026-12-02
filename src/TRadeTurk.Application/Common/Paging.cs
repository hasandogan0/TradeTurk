namespace TRadeTurk.Application.Common;

public static class Paging
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;

    public static (int Skip, int Take) Normalize(int page, int pageSize)
    {
        var take = Math.Clamp(pageSize <= 0 ? DefaultPageSize : pageSize, 1, MaxPageSize);
        var safePage = Math.Max(page, 1);
        return ((safePage - 1) * take, take);
    }
}
