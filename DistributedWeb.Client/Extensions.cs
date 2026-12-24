using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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

            return services;
        }

        public static IEndpointRouteBuilder UseClient(this IEndpointRouteBuilder app)
        {
            var clients = app.ServiceProvider.GetRequiredService<IClients>();
            var clientsProcessor = app.ServiceProvider.GetRequiredService<IClientsProcessor>();
            var myClientsProcessor = app.ServiceProvider.GetRequiredService<IMyClientProcessor>();

            var settings = app.ServiceProvider.GetRequiredService<ClientSettings>();
            var logger = app.ServiceProvider.GetRequiredService<ILogger<WebhookServer>>();

            WebhookServer.StartWebhookServer(settings, app, logger);

            return app;
        }
    }
}