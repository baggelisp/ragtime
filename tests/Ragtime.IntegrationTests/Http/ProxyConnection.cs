using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Ragtime.IntegrationTests.Http;

/// <summary>The test server has no network, so this plays the address of the reverse proxy.</summary>
internal sealed class ProxyConnection(string address = "10.0.0.1") : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, nextMiddleware) =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(address);

            return nextMiddleware(context);
        });
        next(app);
    };
}
