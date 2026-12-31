using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using YAF.Types.Models.Identity;

namespace YAF.OqtaneForums.Identity;

/// <summary>
/// The sign-in manager of the forum users: signs the Oqtane user with the same name in and out. Oqtane and YAF use
/// the same cookie scheme (<c>Identity.Application</c>), a cookie written by YAF would not have the claims of Oqtane.
/// </summary>
public class OqtaneBridgeSignInManager(
    UserManager<AspNetUsers> userManager,
    IHttpContextAccessor contextAccessor,
    IUserClaimsPrincipalFactory<AspNetUsers> claimsFactory,
    IOptions<IdentityOptions> optionsAccessor,
    ILogger<SignInManager<AspNetUsers>> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<AspNetUsers> confirmation)
    : SignInManager<AspNetUsers>(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
{
    // resolved per request, the identity services are scoped
    private SignInManager<IdentityUser> OqtaneSignIn =>
        this.Context.RequestServices.GetRequiredService<SignInManager<IdentityUser>>();

    /// <inheritdoc />
    public override bool IsSignedIn(ClaimsPrincipal principal) => principal.Identity?.IsAuthenticated == true;

    /// <inheritdoc />
    public override async Task SignInWithClaimsAsync(
        AspNetUsers user,
        AuthenticationProperties? authenticationProperties,
        IEnumerable<Claim> additionalClaims)
    {
        if (await this.FindAccountAsync(user) is { } account)
        {
            await this.OqtaneSignIn.SignInAsync(account, authenticationProperties?.IsPersistent ?? false);
        }
    }

    /// <inheritdoc />
    public override async Task RefreshSignInAsync(AspNetUsers user)
    {
        if (await this.FindAccountAsync(user) is { } account)
        {
            var current = await this.Context.AuthenticateAsync(IdentityConstants.ApplicationScheme);

            await this.OqtaneSignIn.SignInAsync(account, current.Properties?.IsPersistent ?? false);
        }
    }

    /// <inheritdoc />
    public override Task SignOutAsync() => this.Context.SignOutAsync(IdentityConstants.ApplicationScheme);

    private async Task<IdentityUser?> FindAccountAsync(AspNetUsers user)
    {
        var account = user.UserName is null
                          ? null
                          : await this.OqtaneSignIn.UserManager.FindByNameAsync(user.UserName);

        if (account is null)
        {
            this.Logger.LogWarning("There is no Oqtane user for the forum user {UserName}", user.UserName);
        }

        return account;
    }
}
