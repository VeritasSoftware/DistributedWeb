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
        public HttpSender()
        {
        }
        
        public async Task SendAsync<T>(T response)
        {
            using var client = new HttpClient();

            //await client.PostAsJsonAsync("http://localhost:8080/receiver/", response);
            await client.PostAsJsonAsync("https://localhost:8080/webhook/", response);
        }
    }
}