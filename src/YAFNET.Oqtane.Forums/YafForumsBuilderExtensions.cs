using Autofac;
using Autofac.Extensions.DependencyInjection;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using YAF.Core.Extensions;
using YAF.OqtaneForums.Identity;
using YAF.OqtaneForums.Middleware;
using YAF.RazorPages;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;

namespace YAF.OqtaneForums;

/// <summary>
/// Adds YAF.NET to an Oqtane site.
/// </summary>
public static class YafForumsBuilderExtensions
{
    /// <summary>
    /// Adds the YAF.NET forum (under <c>/Forums</c>) to the Oqtane site, with the Oqtane users as the accounts.
    /// Call it in <c>Program.cs</c> after <c>AddOqtane</c> and before <c>builder.Build()</c>.
    /// </summary>
    /// <remarks>
    /// This can't be done in an <c>IServerStartup</c>: YAF needs Autofac as the service provider, and Oqtane gives
    /// a module only the service collection. The pipeline is added by <see cref="Startup.ForumsServerStartup"/>.
    /// </remarks>
    /// <param name="builder">The web application builder.</param>
    /// <returns>The builder.</returns>
    public static WebApplicationBuilder AddYafForums(this WebApplicationBuilder builder)
    {
        // Oqtane reads its settings from its own IConfigurationRoot, so this only changes the forum
        var connectionString = builder.Configuration.GetConnectionString(YafForumsOptions.ConnectionStringName);

        if (!string.IsNullOrEmpty(connectionString))
        {
            builder.Configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connectionString });
        }

        builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
        builder.Host.ConfigureContainer<ContainerBuilder>(containerBuilder => containerBuilder.RegisterYafModules());
        builder.Host.ConfigureYafLogging();

        var services = builder.Services;

        services.AddSingleton<YafForumsMarker>();
        services.AddSingleton<IStartupFilter, ForumImageStartupFilter>();
        services.Configure<YafForumsOptions>(builder.Configuration.GetSection(YafForumsOptions.SectionName));

        services.AddRazorPages(
                options => options.Conventions.AddAreaPageRoute(
                    YafForumsOptions.Area,
                    "/SiteMap",
                    $"/{YafForumsOptions.Area}/Sitemap.xml"))
            .AddYafRazorPages(builder.Environment);

        // the identity of the forum users without a cookie scheme, the login cookie of Oqtane is the login;
        // before AddYafCore, which keeps the services that are registered already
        services.AddIdentityCore<AspNetUsers>(options => options.Stores.MaxLengthForKeys = 128)
            .AddUserManager<AspNetUserManager<AspNetUsers>>()
            .AddRoles<AspNetRoles>()
            .AddSignInManager<OqtaneBridgeSignInManager>()
            .AddDefaultTokenProviders();

        AddYafCoreWithoutGlobalLocalization(services, builder.Configuration);

        services.PostConfigure<BoardConfiguration>(
            options =>
            {
                options.Area = YafForumsOptions.Area;

                // no login box, password, two-factor and registration pages of the forum
                options.HostManagesAccounts = true;
            });

        return builder;
    }

    /// <summary>
    /// <c>AddYafCore</c> sets the languages of the forum as the request cultures of the whole application, they are
    /// only used for the forum requests here (<c>UseYafCoreForArea</c>).
    /// </summary>
    private static void AddYafCoreWithoutGlobalLocalization(IServiceCollection services, IConfiguration configuration)
    {
        var existing = services.Where(IsRequestLocalizationOptions).ToHashSet();

        services.AddYafCore(configuration, $"/{YafForumsOptions.Area}", useHostIdentity: true);

        foreach (var descriptor in services.Where(d => IsRequestLocalizationOptions(d) && !existing.Contains(d)).ToList())
        {
            services.Remove(descriptor);
        }
    }

    private static bool IsRequestLocalizationOptions(ServiceDescriptor descriptor) =>
        descriptor.ServiceType == typeof(IConfigureOptions<RequestLocalizationOptions>);
}

/// <summary>
/// Is registered if the application called <see cref="YafForumsBuilderExtensions.AddYafForums"/>.
/// </summary>
internal sealed class YafForumsMarker;
