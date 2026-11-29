using FluentValidation;

namespace ExpenseTracker.Api.Contracts;

public record ExpenseRequest(decimal Amount, DateOnly Date, string? Description, Guid CategoryId);

public record ExpenseResponse(
    Guid Id, decimal Amount, DateOnly Date, string? Description,
    Guid CategoryId, string CategoryName, DateTimeOffset CreatedAt);

public record ExpenseQuery(DateOnly? From, DateOnly? To, Guid? CategoryId, int Page = 1, int PageSize = 20);

public class ExpenseRequestValidator : AbstractValidator<ExpenseRequest>
{
    public ExpenseRequestValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0).PrecisionScale(12, 2, false);

        RuleFor(x => x.Date)
            .GreaterThanOrEqualTo(new DateOnly(2000, 1, 1))
            .Must(d => d <= DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1))
            .WithMessage("Date cannot be in the future.");

        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.CategoryId).NotEmpty();
    }
}

public class ExpenseQueryValidator : AbstractValidator<ExpenseQuery>
{
    public ExpenseQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x)
            .Must(x => x.From is null || x.To is null || x.From <= x.To)
            .WithMessage("'From' must be on or before 'To'.");
    }
}