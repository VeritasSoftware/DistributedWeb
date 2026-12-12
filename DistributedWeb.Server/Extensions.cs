using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DistributedWeb.Server
{
    public static class Extensions
    {
        public static IServiceCollection AddServer(this IServiceCollection services)
        {
            services.AddSingleton<IServers, Servers>();
            services.AddSingleton<IServersProcessor, ServersProcessor>();
            services.AddSingleton<IHttpSender, HttpSender>();
            return services;
        }

        public static IHost UseServer(this IHost host)
        {
            var servers = host.Services.GetRequiredService<IServers>();
            var serversProcessor = host.Services.GetRequiredService<IServersProcessor>();
            return host;
        }
    }
}
