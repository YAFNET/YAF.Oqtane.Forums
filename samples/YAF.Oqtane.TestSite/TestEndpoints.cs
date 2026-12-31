using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Oqtane.Infrastructure;

namespace YAF.OqtaneTestSite;

/// <summary>
/// Only for tests/smoke.cs: a forum request that fails.
/// </summary>
public class TestEndpoints : IServerStartup
{
    public const string ThrowPath = "/Forums/test-throw";

    public void ConfigureServices(IServiceCollection services)
    {
    }

    public void ConfigureMvc(IMvcBuilder mvcBuilder)
    {
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (app is IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet(ThrowPath, IResult () => throw new System.InvalidOperationException("The test page failed on purpose"));
        }
    }
}
