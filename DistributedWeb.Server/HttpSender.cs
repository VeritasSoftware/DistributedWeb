using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace DistributedWeb.Server
{
    public interface IHttpSender
    {
        Task SendAsync<T>(T response);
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
        
        public async Task SendAsync<T>(T response)
        {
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