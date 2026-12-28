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

        public HttpSender(ProcessingInstanceSettings settings, IHttpService httpService)
        {
            _httpService = httpService;
            _settings = settings;
        }
        
        public async Task SendAsync<T>(T response, string[]? responseWebhookUrls = null)
        {
            if (responseWebhookUrls != null)
            {
                foreach (var url in responseWebhookUrls)
                {
                    await _httpService.Client.PostAsJsonAsync(url, response);
                }

                return;
            }

            if (_settings.Webhook.Urls != null)
            {
                foreach (var url in _settings.Webhook.Urls)
                {
                    await _httpService.Client.PostAsJsonAsync(url, response);
                }
            }                        
        }
    }
}