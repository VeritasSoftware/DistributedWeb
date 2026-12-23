using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DistributedWeb.Client
{
    public class HttpReceiver : IHttpReceiver, IDisposable
    {
        private Thread? _thread;
        private HttpListener? _listener;

        private readonly ClientSettings _clientSettings;
        private readonly ILogger<HttpReceiver>? _logger;

        public event Func<ApiResponse, Task>? OnReceived;

        public HttpReceiver(ClientSettings clientSettings, ILogger<HttpReceiver>? logger = null)
        {
            _clientSettings = clientSettings;
            _logger = logger;
        }

        public void Dispose()
        {
            if (_listener != null)
            {
                _listener.Stop();
                _listener.Close();
                _listener = null;
            }
        }

        public async Task StartWebhookServer()
        {
            _listener = new HttpListener();

            _listener.Prefixes.Add(_clientSettings.WebhookUrl);
            _listener.Start();

            Console.WriteLine("Http receiver running...");

            _thread = new Thread(async () =>
            {
                while (true)
                {
                    var context = await _listener.GetContextAsync();

                    _logger?.LogInformation($"HttpReceiver: Received request: {context.Request.HttpMethod} {context.Request.Url}");
                    var request = context.Request;

                    if (request.HttpMethod == "POST")
                    {
                        using (var reader = new System.IO.StreamReader(request.InputStream, request.ContentEncoding))
                        {
                            string payload = reader.ReadToEnd();

                            if (!string.IsNullOrEmpty(payload))
                            {
                                _logger?.LogInformation($"HttpReceiver: Received payload: {payload}");

                                var apiResponse = JsonSerializer.Deserialize<ApiResponse>(payload);

                                _logger?.LogInformation($"HttpReceiver: Received ResponseId: {apiResponse?.ResponseId}");

                                if (OnReceived != null && apiResponse != null)
                                    await OnReceived(apiResponse);
                            }
                            else
                            {
                                _logger?.LogWarning("HttpReceiver: Received empty payload.");
                            }                            
                        }
                    }

                    context.Response.StatusCode = 200;
                    context.Response.Close();
                }
            });

            _thread.Start();
        }
    }
}