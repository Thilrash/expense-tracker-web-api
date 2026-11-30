using FluentValidation;

namespace ExpenseTracker.Api.Contracts;

public record MonthlyReportQuery(int Year, int Month);

public record CategoryTotal(Guid CategoryId, string CategoryName, decimal Total, int Count);

public record MonthlyReportResponse(int Year, int Month, decimal Total, int ExpenseCount, IReadOnlyList<CategoryTotal> Categories);

public class MonthlyReportQueryValidator : AbstractValidator<MonthlyReportQuery>
{
    public MonthlyReportQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100);
        RuleFor(x => x.Month).InclusiveBetween(1, 12);
    }
}