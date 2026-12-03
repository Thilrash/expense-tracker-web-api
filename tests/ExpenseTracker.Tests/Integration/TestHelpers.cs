using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ExpenseTracker.Api.Contracts;

namespace ExpenseTracker.Tests.Integration;

public static class TestHelpers
{
    public const string Password = "a-very-long-password";

    public static async Task<HttpClient> CreateAuthenticatedClientAsync(this ApiFactory factory)
    {
        var client = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@example.com";

        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, Password));
        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    public static async Task<CategoryResponse> CreateCategoryAsync(this HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/categories", new CategoryRequest(name));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CategoryResponse>())!;
    }

    public static async Task<ExpenseResponse> CreateExpenseAsync(
        this HttpClient client, Guid categoryId, decimal amount, DateOnly date, string? description = null)
    {
        var response = await client.PostAsJsonAsync(
            "/api/expenses", new ExpenseRequest(amount, date, description, categoryId));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ExpenseResponse>())!;
    }
}