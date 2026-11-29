using FluentValidation;

namespace ExpenseTracker.Api.Contracts;

public record CategoryRequest(string Name);

public record CategoryResponse(Guid Id, string Name);

public class CategoryRequestValidator : AbstractValidator<CategoryRequest>
{
    public CategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}