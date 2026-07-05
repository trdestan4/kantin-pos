namespace KantinPOS.Contracts.Common;
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
public sealed record ApiError(string Code, string Message);
