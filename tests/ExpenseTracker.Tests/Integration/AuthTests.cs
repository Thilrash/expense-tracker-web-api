using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ExpenseTracker.Api.Auth;
using ExpenseTracker.Api.Contracts;
using ExpenseTracker.Data.Identity;
using Microsoft.Extensions.Options;

namespace ExpenseTracker.Tests.Integration;

[Collection("api")]
public class AuthTests(ApiFactory factory)
{
    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    [Fact]
    public async Task Register_returns_a_token()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(NewEmail(), TestHelpers.Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.False(string.IsNullOrWhiteSpace(auth!.AccessToken));
    }

    [Fact]
    public async Task Register_rejects_a_short_password()
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/auth/register", new RegisterRequest(NewEmail(), "short"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_rejects_a_duplicate_email()
    {
        var client = factory.CreateClient();
        var email = NewEmail();

        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, TestHelpers.Password));
        var second = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, TestHelpers.Password));

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Login_with_correct_credentials_returns_a_token()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, TestHelpers.Password));

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, TestHelpers.Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_look_the_same()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, TestHelpers.Password));

        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "wrong-password-123"));
        var unknownEmail = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(NewEmail(), "wrong-password-123"));

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
    }

    [Fact]
    public async Task Account_is_locked_after_five_failed_logins()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, TestHelpers.Password));

        for (var i = 0; i < 5; i++)
        {
            var failed = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "wrong-password-123"));
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        // Even the correct password is refused while locked out
        var locked = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, TestHelpers.Password));
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
    }

    [Theory]
    [InlineData("/api/categories")]
    [InlineData("/api/expenses")]
    [InlineData("/api/reports/monthly?year=2026&month=12")]
    public async Task Data_endpoints_require_a_token(string url)
    {
        var response = await factory.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Garbage_token_is_rejected()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-real-token");

        var response = await client.GetAsync("/api/categories");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_signed_with_another_key_is_rejected()
    {
        var forger = new JwtTokenService(Options.Create(new JwtOptions
        {
            SigningKey = "a-completely-different-signing-key-0123456789abcdef",
            Issuer = "ExpenseTracker.Api",
            Audience = "ExpenseTracker.Client",
            ExpiryMinutes = 30
        }), TimeProvider.System);
        var forged = forger.Create(new ApplicationUser { Id = "someone", Email = "x@example.com" });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", forged.Token);

        var response = await client.GetAsync("/api/categories");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Health_endpoint_is_public()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}