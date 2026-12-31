using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace YAF.OqtaneForums.Middleware;

/// <summary>
/// The scripts of the forum send the antiforgery token in the default header, Oqtane renames that header for the
/// whole application. The token is copied to the name Oqtane expects, it is still validated.
/// </summary>
public class AntiforgeryHeaderMiddleware(RequestDelegate next, IOptions<AntiforgeryOptions> options)
{
    private const string ForumHeaderName = "RequestVerificationToken";

    /// <summary>
    /// Copies the header.
    /// </summary>
    /// <param name="context">The http context.</param>
    /// <returns>The task.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Request.Headers;
        var hostHeaderName = options.Value.HeaderName;

        if (!string.IsNullOrEmpty(hostHeaderName)
            && !headers.ContainsKey(hostHeaderName)
            && headers.TryGetValue(ForumHeaderName, out var token))
        {
            headers[hostHeaderName] = token;
        }

        return next(context);
    }
}
