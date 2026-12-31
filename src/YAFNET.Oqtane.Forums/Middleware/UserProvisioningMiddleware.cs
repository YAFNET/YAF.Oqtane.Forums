using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using YAF.Core.Context;
using YAF.Core.Identity;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Models.Identity;

namespace YAF.OqtaneForums.Middleware;

/// <summary>
/// Creates the forum user of a signed in Oqtane user that has none yet.
/// </summary>
public class UserProvisioningMiddleware(
    RequestDelegate next,
    ILogger<UserProvisioningMiddleware> logger,
    IOptionsMonitor<YafForumsOptions> options)
{
    private const string SessionKey = "YAF.Oqtane.Provisioned";

    /// <summary>
    /// Creates the forum user if needed, checked once per session.
    /// </summary>
    /// <param name="context">The http context.</param>
    /// <param name="oqtaneUsers">The user manager of Oqtane.</param>
    /// <returns>The task.</returns>
    public async Task InvokeAsync(HttpContext context, UserManager<IdentityUser> oqtaneUsers)
    {
        var userName = context.User.Identity?.IsAuthenticated == true ? context.User.Identity.Name : null;

        if (options.CurrentValue.AutoProvisionUsers && !string.IsNullOrEmpty(userName)
                                                   && context.Session.GetString(SessionKey) != userName
                                                   && await this.ProvisionAsync(oqtaneUsers, userName))
        {
            context.Session.SetString(SessionKey, userName);
        }

        await next(context);
    }

    private async Task<bool> ProvisionAsync(UserManager<IdentityUser> oqtaneUsers, string userName)
    {
        var forumUsers = BoardContext.Current.Get<AspNetUsersManager>();

        var user = await forumUsers.FindUserByNameAsync(userName)
                   ?? await this.CreateIdentityAsync(oqtaneUsers, forumUsers, userName);

        if (user is null)
        {
            return false;
        }

        // YAF shows an identity without a forum user as guest, it does not create the forum user on its own
        if (await BoardContext.Current.Get<IAspNetUsersHelper>().GetUserFromProviderUserKeyAsync(user.Id) is not null)
        {
            return true;
        }

        var boardId = BoardContext.Current.BoardSettings.BoardId;
        var rolesHelper = BoardContext.Current.Get<IAspNetRolesHelper>();

        await rolesHelper.SetupUserRolesAsync(boardId, user);

        if (await rolesHelper.CreateForumUserAsync(user, boardId) is null)
        {
            logger.LogError("Could not create the forum user for the Oqtane user {UserName}", userName);

            return false;
        }

        logger.LogInformation("Created the forum user for the Oqtane user {UserName}", userName);

        return true;
    }

    private async Task<AspNetUsers?> CreateIdentityAsync(
        UserManager<IdentityUser> oqtaneUsers,
        AspNetUsersManager forumUsers,
        string userName)
    {
        var account = await oqtaneUsers.FindByNameAsync(userName);

        if (account?.UserName is null)
        {
            return null;
        }

        var email = account.Email ?? string.Empty;

        var user = new AspNetUsers
        {
            Id = account.Id,
            ApplicationId = BoardContext.Current.BoardSettings.ApplicationId,
            UserName = account.UserName,
            LoweredUserName = account.UserName.ToLowerInvariant(),
            Email = email,
            LoweredEmail = email.ToLowerInvariant(),
            IsApproved = true,
            EmailConfirmed = true,
            CreateDate = DateTime.UtcNow,
            Profile_Birthday = null
        };

        var result = await forumUsers.CreateAsync(user);

        if (result.Succeeded)
        {
            return user;
        }

        logger.LogError(
            "Could not create the forum identity for the Oqtane user {UserName}: {Errors}",
            userName,
            string.Join(", ", result.Errors.Select(e => e.Description)));

        return null;
    }
}
