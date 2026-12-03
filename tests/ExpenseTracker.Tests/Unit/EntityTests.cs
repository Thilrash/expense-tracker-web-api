using ExpenseTracker.Core.Entities;

namespace ExpenseTracker.Tests.Unit;

public class EntityTests
{
    [Fact]
    public void New_expense_gets_an_id_and_a_utc_timestamp()
    {
        var expense = new Expense { UserId = "u1" };

        Assert.NotEqual(Guid.Empty, expense.Id);
        Assert.Equal(TimeSpan.Zero, expense.CreatedAt.Offset);
        Assert.True(DateTimeOffset.UtcNow - expense.CreatedAt < TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Entities_get_unique_ids()
    {
        var first = new Category { Name = "A", UserId = "u1" };
        var second = new Category { Name = "B", UserId = "u1" };

        Assert.NotEqual(first.Id, second.Id);
    }
}