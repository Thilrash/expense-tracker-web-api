using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Api.Contracts;

namespace ExpenseTracker.Tests.Integration;

[Collection("api")]
public class DataIsolationTests(ApiFactory factory)
{
    private static readonly DateOnly Day = new(2026, 11, 15);

    [Fact]
    public async Task Categories_are_private_to_their_owner()
    {
        var alice = await factory.CreateAuthenticatedClientAsync();
        var bob = await factory.CreateAuthenticatedClientAsync();
        var category = await alice.CreateCategoryAsync("Food");

        Assert.Empty((await bob.GetFromJsonAsync<List<CategoryResponse>>("/api/categories"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/categories/{category.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await bob.PutAsJsonAsync($"/api/categories/{category.Id}", new CategoryRequest("Hacked"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.DeleteAsync($"/api/categories/{category.Id}")).StatusCode);

        // Alice's category is untouched
        var mine = await alice.GetFromJsonAsync<CategoryResponse>($"/api/categories/{category.Id}");
        Assert.Equal("Food", mine!.Name);

        // Bob can use the same name, because names are unique per user
        await bob.CreateCategoryAsync("Food");
    }

    [Fact]
    public async Task Expenses_are_private_to_their_owner()
    {
        var alice = await factory.CreateAuthenticatedClientAsync();
        var bob = await factory.CreateAuthenticatedClientAsync();
        var category = await alice.CreateCategoryAsync("Food");
        var expense = await alice.CreateExpenseAsync(category.Id, 10m, Day);

        var bobsList = await bob.GetFromJsonAsync<PagedResponse<ExpenseResponse>>("/api/expenses");
        Assert.Empty(bobsList!.Items);

        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/expenses/{expense.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.DeleteAsync($"/api/expenses/{expense.Id}")).StatusCode);

        var update = new ExpenseRequest(999m, Day, "stolen", category.Id);
        Assert.Equal(HttpStatusCode.NotFound,
            (await bob.PutAsJsonAsync($"/api/expenses/{expense.Id}", update)).StatusCode);

        // Alice's expense is untouched
        var mine = await alice.GetFromJsonAsync<ExpenseResponse>($"/api/expenses/{expense.Id}");
        Assert.Equal(10m, mine!.Amount);
    }

    [Fact]
    public async Task User_cannot_attach_an_expense_to_another_users_category()
    {
        var alice = await factory.CreateAuthenticatedClientAsync();
        var bob = await factory.CreateAuthenticatedClientAsync();
        var alicesCategory = await alice.CreateCategoryAsync("Food");

        var response = await bob.PostAsJsonAsync("/api/expenses",
            new ExpenseRequest(5m, Day, null, alicesCategory.Id));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Monthly_report_only_includes_the_current_users_expenses()
    {
        var alice = await factory.CreateAuthenticatedClientAsync();
        var bob = await factory.CreateAuthenticatedClientAsync();

        var alicesCategory = await alice.CreateCategoryAsync("Food");
        var bobsCategory = await bob.CreateCategoryAsync("Food");
        await alice.CreateExpenseAsync(alicesCategory.Id, 10m, Day);
        await bob.CreateExpenseAsync(bobsCategory.Id, 500m, Day);

        var report = await alice.GetFromJsonAsync<MonthlyReportResponse>("/api/reports/monthly?year=2026&month=11");

        Assert.Equal(10m, report!.Total);
        Assert.Single(report.Categories);
    }
}