namespace ExpenseTracker.Api.Contracts;

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);