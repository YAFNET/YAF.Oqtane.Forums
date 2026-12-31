using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace YAF.OqtaneForums.Middleware;

/// <summary>
/// Redirects the account pages of the forum to the pages of Oqtane. The logout page of the forum stays, it signs the
/// user out with <see cref="Identity.OqtaneBridgeSignInManager"/>.
/// </summary>
public class AccountRedirectMiddleware(RequestDelegate next, IOptionsMonitor<YafForumsOptions> options)
{
    private static readonly PathString AccountPath = new($"/{YafForumsOptions.Area}/Account");

    /// <summary>
    /// Redirects the request if it is an account page.
    /// </summary>
    /// <param name="context">The http context.</param>
    /// <returns>The task.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments(AccountPath, StringComparison.OrdinalIgnoreCase, out var rest))
        {
            return next(context);
        }

        // the login page of Oqtane has the "forgot password" function
        var target = rest.Value?.Trim('/').ToLowerInvariant() switch
        {
            "login" or "forgotpassword" or "resetpassword" => options.CurrentValue.LoginUrl,
            "register" => options.CurrentValue.RegisterUrl,
            _ => null
        };

        if (target is null)
        {
            return next(context);
        }

        // the query is not case-sensitive
        var returnUrl = context.Request.Query["returnUrl"].FirstOrDefault();

        if (!IsLocalUrl(returnUrl))
        {
            returnUrl = $"/{YafForumsOptions.Area}";
        }

        context.Response.Redirect(QueryHelpers.AddQueryString(target, "returnurl", returnUrl!));

        return Task.CompletedTask;
    }

    private static bool IsLocalUrl(string? url) =>
        url is ['/', ..] and not ['/', '/' or '\\', ..] && !url.Any(char.IsControl);
}
