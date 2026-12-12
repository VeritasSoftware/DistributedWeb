using System;
using System.Threading.Tasks;

namespace DistributedWeb.Client
{
    public interface IHttpReceiver
    {
        event Func<ApiResponse, Task>? OnReceived;

        void Dispose();
        Task StartWebhookServer(string baseUrl = "http://localhost:8080/receiver/");
    }
}