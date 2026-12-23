using System;
using System.Threading.Tasks;

namespace DistributedWeb.Client
{
    public interface IHttpReceiver
    {
        event Func<ApiResponse, Task>? OnReceived;

        void Dispose();
        Task StartWebhookServer();
    }
}