using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace YAF.OqtaneForums.Middleware;

/// <summary>
/// The package has its images below the area (<c>/Forums/images</c>), but YAF 4.2.4 links some without it
/// (<c>/images/Logos/YAFLogo.svg</c>). Missing <c>/images/*</c> files are served from the area. A startup filter,
/// because it has to run before the static files of Oqtane.
/// </summary>
internal sealed class ForumImageStartupFilter(IWebHostEnvironment environment) : IStartupFilter
{
    private static readonly PathString ImagesPath = new("/images");

    private static readonly PathString AreaPath = new($"/{YafForumsOptions.Area}");

    /// <inheritdoc />
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(
            (context, nextMiddleware) =>
            {
                var path = context.Request.Path;
                var files = environment.WebRootFileProvider;

                if (path.StartsWithSegments(ImagesPath)
                    && !files.GetFileInfo(path.Value!).Exists
                    && files.GetFileInfo(AreaPath.Add(path).Value!).Exists)
                {
                    context.Request.Path = AreaPath.Add(path);
                }

                return nextMiddleware(context);
            });

        next(app);
    };
}
