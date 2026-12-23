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

        public HttpSender(ProcessingInstanceSettings settings)
        {
            _settings = settings;
        }
        
        public async Task SendAsync<T>(T response)
        {
            using var client = new HttpClient();

            if (_settings.Webhook.Urls != null)
            {
                foreach (var url in _settings.Webhook.Urls)
                {
                    await client.PostAsJsonAsync(url, response);
                }
            }                        
        }
    }
}