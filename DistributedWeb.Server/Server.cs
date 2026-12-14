using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DistributedWeb.Server
{
    public abstract class BaseServer
    {
        public string? ResponseId { get; set; }
    }

    public class Server : BaseServer
    {        
        public Func<Task<object?>>? Exec { get; set; }
    }

    public class ServersProcessor : IServersProcessor
    {
        private readonly IHttpSender _httpSender;
        private readonly ILogger<ServersProcessor>? _logger;

        public ServersProcessor(IHttpSender httpSender, ILogger<ServersProcessor>? logger = null)
        {
            _httpSender = httpSender;
            _logger = logger;
        }

        public async Task ProcessServerAsync(Server server)
        {
            var thread = new Thread(async () =>
            {
                if (server != null && server.Exec != null)
                {
                    _logger?.LogInformation($"Processing server with ResponseId: {server.ResponseId}");
                    var result = await server.Exec();

                    _logger?.LogInformation($"Sending response for ResponseId: {server.ResponseId}");
                    await _httpSender.SendAsync(new ApiResponse
                    {
                        ResponseId = server.ResponseId ?? string.Empty,
                        Response = result
                    });
                }
            });

            thread.Start();
        }
    }

    public class Servers : IServers
    {
        private readonly ILogger<Servers>? _logger;

        public Servers(ILogger<Servers>? logger= null)
        {
            _logger = logger;
        }

        public async Task AddAsync(string responseId, IProcessingInstanceDispatcher addProcessingInstance)
        {
            _logger?.LogInformation($"Invoking IDispatchProcessingInstance:DispatchAsync for ResponseId: {responseId}");
            await addProcessingInstance.DispatchAsync(responseId);
        }
    }
}