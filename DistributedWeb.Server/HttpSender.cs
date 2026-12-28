using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace DistributedWeb.Server
{
    public interface IHttpSender
    {
        Task SendAsync<T>(T response, string[]? responseWebhookUrls = null);
    }

    public class HttpSender : IHttpSender
    {
        private readonly ProcessingInstanceSettings _settings;
        private readonly IHttpService _httpService;
        private readonly ILogger<HttpSender>? _logger;

        public HttpSender(ProcessingInstanceSettings settings, IHttpService httpService, ILogger<HttpSender>? logger = null)
        {
            _httpService = httpService;
            _settings = settings;
            _logger = logger;
        }
        
        public async Task SendAsync<T>(T response, string[]? responseWebhookUrls = null)
        {
            if (responseWebhookUrls != null)
            {
                foreach (var url in responseWebhookUrls)
                {
                    _logger?.LogInformation($"HttpSender: Sending response to POST {url}");
                    await _httpService.Client.PostAsJsonAsync(url, response);
                    _logger?.LogInformation($"HttpSender: Sent response to POST {url}");
                }

                return;
            }

            if (_settings.Webhook.Urls != null)
            {
                foreach (var url in _settings.Webhook.Urls)
                {
                    _logger?.LogInformation($"HttpSender: Sending response to POST {url}");
                    await _httpService.Client.PostAsJsonAsync(url, response);
                    _logger?.LogInformation($"HttpSender: Sent response to POST {url}");
                }
            }                        
        }
    }
}