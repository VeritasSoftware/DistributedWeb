using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace DistributedWeb.Client
{
    public class WebhookServer
    {      
        public static event Func<ApiResponse, Task>? OnReceived;

        public static void StartWebhookServer(ClientSettings clientSettings, IEndpointRouteBuilder app, ILogger<WebhookServer>? logger = null)
        {
            app.MapPost(clientSettings.WebhookUrlRoute, async (HttpRequest request) =>
            {
                using var reader = new StreamReader(request.Body);

                var payload = await reader.ReadToEndAsync();

                if (!string.IsNullOrEmpty(payload))
                {
                    logger?.LogInformation($"WebhookServer: Received payload: {payload}");

                    var apiResponse = JsonSerializer.Deserialize<ApiResponse>(payload);

                    logger?.LogInformation($"WebhookServer: Received ResponseId: {apiResponse?.ResponseId}");

                    if (OnReceived != null && apiResponse != null)
                        await OnReceived(apiResponse);
                }
                else
                {
                    logger?.LogWarning("WebhookServer: Received empty payload.");
                }
            });
        }
    }
}