using ExpenseTracker.Core.Abstractions;

namespace ExpenseTracker.Api.Infrastructure;

public class DevCurrentUser : ICurrentUser
{
    public string UserId => "dev-user-id";
}