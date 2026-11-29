namespace ExpenseTracker.Core.Abstractions;

public interface ICurrentUser
{
    string UserId { get; }
}