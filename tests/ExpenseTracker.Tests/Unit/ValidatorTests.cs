using System.Globalization;

using ExpenseTracker.Api.Contracts;

namespace ExpenseTracker.Tests.Unit;

public class ExpenseRequestValidatorTests
{
    private readonly ExpenseRequestValidator _validator = new();
    
    private static ExpenseRequest Valid() =>
        new(25.50m, new DateOnly(2026, 11, 15), "Lunch", Guid.NewGuid());
    
    private static decimal Dec(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);
    
    [Fact]
    public void Valid_request_passes() => Assert.True(_validator.Validate(Valid()).IsValid);
    
    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("1.234")]
    [InlineData("10000000000000.01")]
    public void Invalid_amount_fails(string amount)
    {
        var result = _validator.Validate(Valid() with { Amount = Dec(amount) });
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ExpenseRequest.Amount));
    }
    
    [Theory]
    [InlineData("0.01")]
    [InlineData("9999999999.99")]
    public void Boundary_amounts_pass(string amount) =>
        Assert.True(_validator.Validate(Valid() with { Amount = Dec(amount) }).IsValid);

    [Fact]
    public void Future_date_fails()
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30);
        Assert.False(_validator.Validate(Valid() with { Date = date }).IsValid);
    }
    
    [Fact]
    public void Tomorrow_is_allowed_to_cover_time_zone_differences()
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        Assert.True(_validator.Validate(Valid() with { Date = date }).IsValid);
    }
    
    [Fact]
    public void Date_before_2000_fails() =>
        Assert.False(_validator.Validate(Valid() with { Date = new DateOnly(1999, 12, 31) }).IsValid);
    
    [Fact]
    public void Description_is_limited_to_500_characters()
    {
        Assert.True(_validator.Validate(Valid() with { Description = new string('x', 500) }).IsValid);
        Assert.False(_validator.Validate(Valid() with { Description = new string('x', 501) }).IsValid);
    }
    
    [Fact]
    public void Empty_category_id_fails() =>
        Assert.False(_validator.Validate(Valid() with { CategoryId = Guid.Empty }).IsValid);
}

public class OtherValidatorTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Category_name_cannot_be_blank(string name) =>
        Assert.False(new CategoryRequestValidator().Validate(new CategoryRequest(name)).IsValid);

    [Fact]
    public void Category_name_is_limited_to_100_characters()
    {
        var validator = new CategoryRequestValidator();
        Assert.True(validator.Validate(new CategoryRequest(new string('a', 100))).IsValid);
        Assert.False(validator.Validate(new CategoryRequest(new string('a', 101))).IsValid);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void Invalid_paging_fails(int page, int pageSize) =>
        Assert.False(new ExpenseQueryValidator()
            .Validate(new ExpenseQuery(null, null, null, page, pageSize)).IsValid);

    [Fact]
    public void From_after_to_fails() =>
        Assert.False(new ExpenseQueryValidator().Validate(
            new ExpenseQuery(new DateOnly(2026, 11, 20), new DateOnly(2026, 11, 10), null)).IsValid);

    [Fact]
    public void Valid_query_passes() =>
        Assert.True(new ExpenseQueryValidator().Validate(
            new ExpenseQuery(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), null)).IsValid);

    [Theory]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    [InlineData(1999, 6)]
    public void Invalid_report_month_fails(int year, int month) =>
        Assert.False(new MonthlyReportQueryValidator().Validate(new MonthlyReportQuery(year, month)).IsValid);

    [Theory]
    [InlineData("not-an-email", "a-very-long-password")]
    [InlineData("a@example.com", "")]
    public void Invalid_registration_fails(string email, string password) =>
        Assert.False(new RegisterRequestValidator().Validate(new RegisterRequest(email, password)).IsValid);
}