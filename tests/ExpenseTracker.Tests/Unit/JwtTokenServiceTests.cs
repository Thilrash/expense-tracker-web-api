using System.Text;
using ExpenseTracker.Api.Auth;
using ExpenseTracker.Data.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ExpenseTracker.Tests.Unit;

public class JwtTokenServiceTests
{
    private const string Key = "unit-test-signing-key-that-is-long-enough-123456";
    private const string OtherKey = "a-different-signing-key-that-is-also-long-enough-99";

    private static readonly ApplicationUser User =
        new() { Id = "user-123", Email = "a@example.com", UserName = "a@example.com" };

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static JwtTokenService CreateService(DateTimeOffset now) =>
        new(Options.Create(new JwtOptions
        {
            SigningKey = Key, Issuer = "test-issuer", Audience = "test-audience", ExpiryMinutes = 30
        }), new FixedTimeProvider(now));

    private static TokenValidationParameters Parameters(string key) => new()
    {
        ValidIssuer = "test-issuer",
        ValidAudience = "test-audience",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        ClockSkew = TimeSpan.Zero
    };

    [Fact]
    public async Task Token_has_the_expected_claims_and_expiry()
    {
        var now = DateTimeOffset.UtcNow;
        var token = CreateService(now).Create(User);

        Assert.Equal(now.AddMinutes(30), token.ExpiresAt);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, Parameters(Key));
        Assert.True(result.IsValid);

        var jwt = (JsonWebToken)result.SecurityToken;
        Assert.Equal("user-123", jwt.Subject);
        Assert.Equal("a@example.com", jwt.GetClaim(JwtRegisteredClaimNames.Email).Value);
    }

    [Fact]
    public async Task Token_is_rejected_when_checked_with_a_different_key()
    {
        var token = CreateService(DateTimeOffset.UtcNow).Create(User);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, Parameters(OtherKey));

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Expired_token_is_rejected()
    {
        var token = CreateService(DateTimeOffset.UtcNow.AddHours(-2)).Create(User);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, Parameters(Key));

        Assert.False(result.IsValid);
    }
}