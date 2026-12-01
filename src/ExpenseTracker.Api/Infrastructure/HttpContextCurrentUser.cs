using ExpenseTracker.Core.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ExpenseTracker.Api.Infrastructure;

public class HttpContextCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string UserId =>
        accessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? throw new InvalidOperationException("No authenticated user.");
}