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

            //await client.PostAsJsonAsync("http://localhost:8080/receiver/", response);
            //await client.PostAsJsonAsync("https://localhost:8080/webhook/", response);

            await client.PostAsJsonAsync(_settings.Webhook.Url, response);
        }
    }
}