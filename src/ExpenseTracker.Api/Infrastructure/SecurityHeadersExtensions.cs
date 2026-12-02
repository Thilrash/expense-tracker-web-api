namespace ExpenseTracker.Api.Infrastructure;

public static class SecurityHeadersExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app, bool isDevelopment) =>
        app.Use(async (context, next) =>
        {
            // OnStarting runs when the response begins, so the headers also survive error responses
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

                // The Scalar docs page needs scripts, so skip the CSP in development
                if (!isDevelopment)
                    headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";

                if (context.Request.Path.StartsWithSegments("/api"))
                    headers["Cache-Control"] = "no-store";

                return Task.CompletedTask;
            });

            await next();
        });
}