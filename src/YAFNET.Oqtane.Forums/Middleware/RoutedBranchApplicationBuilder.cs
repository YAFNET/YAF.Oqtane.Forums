using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace YAF.OqtaneForums.Middleware;

/// <summary>
/// An application builder whose branches (<c>UseWhen</c>) know the endpoints of the application.
/// </summary>
/// <remarks>
/// <see cref="WebApplication"/> removes the global route builder from its branches. The middlewares that execute a
/// request again with another path (url rewriting, error page, status code pages) then don't route the new path.
/// <c>UseYafCoreForArea</c> of YAF 4.2.3 uses them in branches: the category urls (<c>/Forums/category/1/name</c>)
/// were not found.
/// </remarks>
/// <param name="app">The application.</param>
internal sealed class RoutedBranchApplicationBuilder(IApplicationBuilder app) : IApplicationBuilder
{
    // RerouteHelper.GlobalRouteBuilderKey of ASP.NET Core, it is internal
    private const string GlobalRouteBuilderKey = "__GlobalEndpointRouteBuilder";

    /// <inheritdoc />
    public IServiceProvider ApplicationServices
    {
        get => app.ApplicationServices;
        set => app.ApplicationServices = value;
    }

    /// <inheritdoc />
    public IFeatureCollection ServerFeatures => app.ServerFeatures;

    /// <inheritdoc />
    public IDictionary<string, object?> Properties => app.Properties;

    /// <inheritdoc />
    public IApplicationBuilder Use(Func<RequestDelegate, RequestDelegate> middleware)
    {
        app.Use(middleware);

        return this;
    }

    /// <inheritdoc />
    public IApplicationBuilder New()
    {
        var branch = app.New();

        if (app.Properties.TryGetValue(GlobalRouteBuilderKey, out var routeBuilder))
        {
            branch.Properties[GlobalRouteBuilderKey] = routeBuilder;
        }

        return branch;
    }

    /// <inheritdoc />
    public RequestDelegate Build() => app.Build();
}
