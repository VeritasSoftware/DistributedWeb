using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DistributedWeb.Client
{
    public static class Extensions
    {
        public static IServiceCollection AddClient(this IServiceCollection services)
        {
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
