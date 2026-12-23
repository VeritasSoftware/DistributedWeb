using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;

namespace DistributedWeb.Client
{
    public static class Extensions
    {
        public static IServiceCollection AddClient(this IServiceCollection services, Action<ClientSettings> getSettings)
        {
            var settings = new ClientSettings();

            getSettings(settings);

            services.AddSingleton(settings);
            services.AddSingleton<IClients, Clients>();
            services.AddSingleton<IClientsProcessor, ClientsProcessor>();
            services.AddSingleton<IMyClientProcessor, MyClientProcessor>();
            services.AddSingleton<IHttpReceiver, HttpReceiver>();

            services.AddHostedService<ReceiverBackgroundService>();

            return services;
        }

        public static IHost UseClient(this IHost host)
        {
            var clients = host.Services.GetRequiredService<IClients>();
            var clientsProcessor = host.Services.GetRequiredService<IClientsProcessor>();
            var myClientsProcessor = host.Services.GetRequiredService<IMyClientProcessor>();
            return host;
        }
    }
}
