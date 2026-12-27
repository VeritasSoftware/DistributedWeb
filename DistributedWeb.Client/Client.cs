using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace DistributedWeb.Client
{
    public class Client
    {
        public string RequestId { get; set; } = Guid.NewGuid().ToString();

        public Func<Task<string>>? Exec { get; set; }

        public Func<ApiResponse, Task>? OnCompleted;
    }

    public class MyClientProcessor : IMyClientProcessor
    {
        private readonly IClients _clients;
        private static ConcurrentDictionary<string, string> _requestsBeingProcessed = new ConcurrentDictionary<string, string>();
        private readonly ILogger<MyClientProcessor>? _logger;
        public MyClientProcessor(IClients clients, IClientsProcessor clientsProcessor, ILogger<MyClientProcessor>? logger = null)
        {
            _clients = clients;
            clientsProcessor.OnClientProcessingCompleted += ClientsProcessor_OnClientProcessingCompleted;
            _logger = logger;
            WebhookServer.OnReceived += WebhookServer_OnReceived;
        }

        private async Task ClientsProcessor_OnClientProcessingCompleted(string requestId, string responseId)
        {
            _requestsBeingProcessed[responseId] = requestId;
            await Task.CompletedTask;
        }

        private async Task WebhookServer_OnReceived(ApiResponse apiResponse)
        {
            _logger?.LogInformation($"WebhookServer_OnReceived: Received ResponseId: {apiResponse.ResponseId}");

            if (apiResponse != null && _requestsBeingProcessed.TryGetValue(apiResponse.ResponseId, out var requestId))
            {
                var client = _clients.Get(requestId);
                if (client != null)
                {
                    _logger?.LogInformation($"WebhookServer_OnReceived: Invoking OnCompleted for RequestId: {requestId}");
                    await client.OnCompleted?.Invoke(apiResponse);
                    _clients.Remove(requestId);
                    _requestsBeingProcessed.TryRemove(apiResponse.ResponseId, out _);
                }
            }
            else
            {
                Console.WriteLine($"ResponseId: {apiResponse?.ResponseId} not found in processing dictionary.");
            }
            await Task.CompletedTask;
        }
    }

    public class ClientsProcessor : IClientsProcessor
    {
        public event Func<string, string, Task>? OnClientProcessingCompleted;

        public ClientsProcessor(IClients clients)
        {
            clients.OnClientAdded += ProcessClient;
        }
        public async Task ProcessClient(Client client)
        {
            if (client == null || client.Exec == null || string.IsNullOrEmpty(client.RequestId))
            {
                throw new ArgumentNullException($"{nameof(client)} or {nameof(client.Exec)} or {nameof(client.RequestId)} is null.");
            }

            var responseId = await client.Exec();

            if (OnClientProcessingCompleted != null)
            {
                await OnClientProcessingCompleted(client.RequestId, responseId);
            }
        }
    }

    public class Clients : IClients
    {
        public event Func<Client, Task>? OnClientAdded;
        private readonly ConcurrentDictionary<string, Client> _list;

        public Clients()
        {
            _list = new ConcurrentDictionary<string, Client>();
        }

        public void Add(Client client)
        {
            _list.TryAdd(client.RequestId, client);
            if (OnClientAdded != null)
            {
                OnClientAdded.Invoke(client);
            }
        }
        public Client? Remove(string requestId)
        {
            if (_list.TryGetValue(requestId, out var client))
            {
                _list.TryRemove(requestId, out _);
                return client;
            }   

            return null;
        }
        public Client? Get(string requestId)
        {
            if (_list.TryGetValue(requestId, out var client))
            {
                return client;
            }
            else
            {
                return null;
            }
        }
        public int Count => _list.Count;
    }
}