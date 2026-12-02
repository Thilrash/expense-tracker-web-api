using ExpenseTracker.Api.Auth;
using ExpenseTracker.Api.Contracts;
using ExpenseTracker.Data.Identity;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ExpenseTracker.Api.Controllers;

[ApiController]
[AllowAnonymous]
[EnableRateLimiting("auth")]
[Route("api/auth")]
public class AuthController(UserManager<ApplicationUser> userManager, JwtTokenService tokens, ILogger<AuthController> logger) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var email = request.Email.Trim();
        var user = new ApplicationUser { UserName = email, Email = email };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(error.Code, error.Description);
            return ValidationProblem(ModelState);
        }

        var token = tokens.Create(user);
        logger.LogInformation("User {UserId} registered", user.Id);
        return new AuthResponse(token.Token, token.ExpiresAt, email);
    }
    
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null) return InvalidCredentials();

        if (await userManager.IsLockedOutAsync(user))
        {
            logger.LogWarning("Login blocked, user {UserId} is locked out", user.Id);
            return Problem(statusCode: StatusCodes.Status429TooManyRequests,
                title: "Too many failed attempts. Try again later.");
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user); // counts toward lockout
            logger.LogWarning("Failed login for user {UserId}", user.Id);
            return InvalidCredentials();
        }

        await userManager.ResetAccessFailedCountAsync(user);

        var token = tokens.Create(user);
        return new AuthResponse(token.Token, token.ExpiresAt, user.Email!);
    }
    
    // Same message for unknown email and wrong password, so attackers can't tell which it was
    private ActionResult InvalidCredentials() =>
        Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid email or password.");
}