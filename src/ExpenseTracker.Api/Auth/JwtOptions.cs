using System.ComponentModel.DataAnnotations;

namespace ExpenseTracker.Api.Auth;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required, MinLength(32)] public string SigningKey { get; set; } = "";
    [Required] public string Issuer { get; set; } = "";
    [Required] public string Audience { get; set; } = "";
    [Required, Range(1, 1440)] public int ExpiryMinutes { get; set; } = 30;
}