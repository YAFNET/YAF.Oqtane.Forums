using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Oqtane.Infrastructure;

using YAF.Core.Extensions;
using YAF.OqtaneForums.Middleware;
using YAF.Types.Interfaces;

namespace YAF.OqtaneForums.Startup;

/// <summary>
/// Adds the forum to the pipeline of Oqtane. Oqtane finds this class on its own and calls it after its routing,
/// authentication and authorization, that is where <c>UseYafCoreForArea</c> has to run.
/// </summary>
public class ForumsServerStartup : IServerStartup
{
    /// <inheritdoc />
    public void ConfigureServices(IServiceCollection services)
    {
        // see YafForumsBuilderExtensions.AddYafForums
    }

    /// <inheritdoc />
    public void ConfigureMvc(IMvcBuilder mvcBuilder)
    {
    }

    /// <inheritdoc />
    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (app.ApplicationServices.GetService<YafForumsMarker>() is null)
        {
            app.ApplicationServices.GetRequiredService<ILogger<ForumsServerStartup>>().LogError(
                "The forum is not available: call builder.AddYafForums() in Program.cs before builder.Build().");

            return;
        }

        app.RegisterAutofac();

        new RoutedBranchApplicationBuilder(app).UseYafCoreForArea(
            app.ApplicationServices.GetRequiredService<IServiceLocator>(),
            configureForumRequests: forum =>
            {
                // Oqtane catches all exceptions, writes them to its log and answers with an empty 200 response:
                // the error page of the forum has to come first
                forum.UseExceptionHandler($"/{YafForumsOptions.Area}/Error");

                // Oqtane uses the output cache already, a second one fails if it finds the feature of the first one
                forum.Use(
                    (context, next) =>
                    {
                        context.Features.Set<IOutputCacheFeature>(null);

                        return next(context);
                    });

                forum.UseMiddleware<AntiforgeryHeaderMiddleware>();
                forum.UseMiddleware<AccountRedirectMiddleware>();

                // before anything loads the page user, so the first visit is not shown as guest
                forum.UseMiddleware<UserProvisioningMiddleware>();
            });

        // Oqtane maps the pages and controllers, but not the hubs
        if (app is IEndpointRouteBuilder endpoints)
        {
            endpoints.MapYafHubs();
        }
    }
}
