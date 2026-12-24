using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Net.Http.Json;

namespace DistributedWeb.Server
{
    public static class Extensions
    {
        public static IServiceCollection AddServer(this IServiceCollection services)
        {
            services.AddSingleton<IServers, Servers>();

            return services;
        }

        public static IServiceCollection AddProcessingInstance(this IServiceCollection services, Action<ProcessingInstanceSettings> addSettings)
        {
            var settings = new ProcessingInstanceSettings();

            addSettings(settings);

            services.AddHttpClient<IHttpService, HttpService>();

            services.AddSingleton(settings);
            services.AddSingleton<IServersProcessor, ServersProcessor>();
            services.AddSingleton<IHttpSender, HttpSender>();
            
            return services;
        }

        public static IHost UseServer(this IHost host)
        {
            var servers = host.Services.GetRequiredService<IServers>();
            return host;
        }

        public static IHost UseProcessingInstance(this IHost host)
        {
            var serversProcessor = host.Services.GetRequiredService<IServersProcessor>();
            return host;
        }
    }
}
