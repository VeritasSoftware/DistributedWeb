using Microsoft.Extensions.Hosting;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DistributedWeb.Client
{
    public class ReceiverBackgroundService : BackgroundService
    {
        private readonly IHttpReceiver _receiver;

        public static event Func<ApiResponse, Task>? OnCompleted;

        public ReceiverBackgroundService(IHttpReceiver receiver)
        {
            _receiver = receiver;
            _receiver.OnReceived += Receiver_OnReceived;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }
        }

        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            await _receiver.StartWebhookServer();            

            await base.StartAsync(cancellationToken);
        }

        private async Task Receiver_OnReceived(ApiResponse arg)
        {
            if (OnCompleted != null)
            {
                await OnCompleted(arg);
            }
        }
    }
}
