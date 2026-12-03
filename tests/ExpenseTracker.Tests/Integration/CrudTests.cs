using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Api.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Tests.Integration;

[Collection("api")]
public class CategoryTests(ApiFactory factory)
{
    [Fact]
    public async Task Duplicate_name_returns_conflict()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        await client.CreateCategoryAsync("Food");

        var response = await client.PostAsJsonAsync("/api/categories", new CategoryRequest("Food"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Category_with_expenses_cannot_be_deleted()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var category = await client.CreateCategoryAsync("Food");
        await client.CreateExpenseAsync(category.Id, 10m, new DateOnly(2026, 11, 15));

        var response = await client.DeleteAsync($"/api/categories/{category.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Unused_category_can_be_renamed_and_deleted()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var category = await client.CreateCategoryAsync("Food");

        var rename = await client.PutAsJsonAsync($"/api/categories/{category.Id}", new CategoryRequest("Groceries"));
        Assert.Equal(HttpStatusCode.NoContent, rename.StatusCode);

        var renamed = await client.GetFromJsonAsync<CategoryResponse>($"/api/categories/{category.Id}");
        Assert.Equal("Groceries", renamed!.Name);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/categories/{category.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/categories/{category.Id}")).StatusCode);
    }
}

[Collection("api")]
public class ExpenseTests(ApiFactory factory)
{
    private static readonly DateOnly Day = new(2026, 11, 15);

    [Fact]
    public async Task Expense_can_be_created_read_updated_and_deleted()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var category = await client.CreateCategoryAsync("Food");

        var created = await client.CreateExpenseAsync(category.Id, 12.50m, Day, "Lunch");
        Assert.Equal("Food", created.CategoryName);

        var read = await client.GetFromJsonAsync<ExpenseResponse>($"/api/expenses/{created.Id}");
        Assert.Equal(12.50m, read!.Amount);
        Assert.Equal("Lunch", read.Description);

        var update = await client.PutAsJsonAsync($"/api/expenses/{created.Id}",
            new ExpenseRequest(15m, Day, "Late lunch", category.Id));
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var updated = await client.GetFromJsonAsync<ExpenseResponse>($"/api/expenses/{created.Id}");
        Assert.Equal(15m, updated!.Amount);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/expenses/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/expenses/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task Negative_amount_returns_a_validation_problem()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var category = await client.CreateCategoryAsync("Food");

        var response = await client.PostAsJsonAsync("/api/expenses", new ExpenseRequest(-5m, Day, null, category.Id));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Amount", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Unknown_category_returns_a_validation_problem()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/expenses", new ExpenseRequest(5m, Day, null, Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_supports_filters_and_paging()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var food = await client.CreateCategoryAsync("Food");
        var transport = await client.CreateCategoryAsync("Transport");

        await client.CreateExpenseAsync(food.Id, 10m, new DateOnly(2026, 11, 1));
        await client.CreateExpenseAsync(food.Id, 20m, new DateOnly(2026, 11, 15));
        await client.CreateExpenseAsync(transport.Id, 30m, new DateOnly(2026, 11, 20));

        var byDate = await client.GetFromJsonAsync<PagedResponse<ExpenseResponse>>(
            "/api/expenses?from=2026-11-10&to=2026-11-30");
        Assert.Equal(2, byDate!.TotalCount);

        var byCategory = await client.GetFromJsonAsync<PagedResponse<ExpenseResponse>>(
            $"/api/expenses?categoryId={transport.Id}");
        Assert.Single(byCategory!.Items);

        var firstPage = await client.GetFromJsonAsync<PagedResponse<ExpenseResponse>>("/api/expenses?page=1&pageSize=2");
        Assert.Equal(3, firstPage!.TotalCount);
        Assert.Equal(2, firstPage.Items.Count);
        Assert.Equal(new DateOnly(2026, 11, 20), firstPage.Items[0].Date); // newest first
    }

    [Fact]
    public async Task Invalid_paging_returns_bad_request()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/expenses?pageSize=1000");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

[Collection("api")]
public class ReportTests(ApiFactory factory)
{
    [Fact]
    public async Task Monthly_report_totals_per_category_and_respects_month_boundaries()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var food = await client.CreateCategoryAsync("Food");
        var transport = await client.CreateCategoryAsync("Transport");

        await client.CreateExpenseAsync(food.Id, 10.50m, new DateOnly(2026, 11, 10));
        await client.CreateExpenseAsync(food.Id, 4.50m, new DateOnly(2026, 11, 20));
        await client.CreateExpenseAsync(transport.Id, 5m, new DateOnly(2026, 11, 30));
        await client.CreateExpenseAsync(food.Id, 99m, new DateOnly(2026, 12, 1));   // next month
        await client.CreateExpenseAsync(food.Id, 99m, new DateOnly(2026, 10, 31));  // previous month

        var report = await client.GetFromJsonAsync<MonthlyReportResponse>("/api/reports/monthly?year=2026&month=11");

        Assert.Equal(20m, report!.Total);
        Assert.Equal(3, report.ExpenseCount);
        Assert.Equal(2, report.Categories.Count);
        Assert.Equal("Food", report.Categories[0].CategoryName);   // largest first
        Assert.Equal(15m, report.Categories[0].Total);
        Assert.Equal("Transport", report.Categories[1].CategoryName);
    }

    [Fact]
    public async Task Month_with_no_data_returns_zeros()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var report = await client.GetFromJsonAsync<MonthlyReportResponse>("/api/reports/monthly?year=2026&month=1");

        Assert.Equal(0m, report!.Total);
        Assert.Empty(report.Categories);
    }

    [Fact]
    public async Task Invalid_month_returns_bad_request()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/reports/monthly?year=2026&month=13");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}