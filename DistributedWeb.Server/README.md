# Distributed API Server & Processing Instance SDK

[![NuGet](https://img.shields.io/badge/NuGet-DistributedWeb.Server-blue)](https://www.nuget.org/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

`DistributedWeb.Server` is the core .NET library for implementing the **Distributed Web Architecture** on the server side. It provides two main decoupled capabilities:
1. **API Web Server**: Receives incoming requests and offloads processing immediately without blocking threads.
2. **Processing Instance**: Handles heavy backend workloads asynchronously on background threads and pushes completed responses back to clients via webhooks.

---

## 🌟 Architecture Overview

- **API Server**: Receives client requests, generates a unique `ResponseId`, registers the request with `IServers`, and uses `IProcessingInstanceDispatcher` to dispatch the work to a processing instance.
- **Processing Instance**: Receives the dispatch request, processes the logic asynchronously on background threads via `IServersProcessor`, and delivers the response to the client webhook.

---

## 📦 Installation

Install the package via NuGet:

```bash
dotnet add package DistributedWeb.Server
```

---

## 🚀 Quick Start Guide

### 1. API Server Setup

Configure the server in your API project's `Program.cs`:

```csharp
builder.Services.AddHttpClient();

builder.Services.AddScoped<IProcessingInstanceDispatcher<DispatchData>, ProcessingInstanceDispatcherWithWebhookUrl>();
```

#### Sample API Endpoint & Dispatcher:

If you know the Url of the response Webhook Server, configure your Processing Instance settings.

Or you can pass the Url in the request from the Client.

##### API Endpoint:

```csharp
app.MapGet("weatherforecast/{responseWebhookUrl}", async (string responseWebhookUrl,
                                                    [FromServices] IProcessingInstanceDispatcher<DispatchData> dispatcher) =>
{
    app.Logger.LogInformation("API: Received request for weather forecast.");

    var responseId = Guid.NewGuid().ToString();

    app.Logger.LogInformation($"API: Dispatching to Processing Instance with ResponseId: {responseId}");
    var dispatchData = new DispatchData
    {
        ResponseId = responseId,
        ResponseWebhookUrl = Uri.UnescapeDataString(responseWebhookUrl)
    };

    await dispatcher.DispatchAsync(responseId, dispatchData);

    app.Logger.LogInformation($"API: responseId: {responseId}");
    return Results.Ok(responseId);
})
.WithName("GetWeatherForecast_WebhookUrl_InRequest");
```

##### Dispatcher:

```csharp
internal class ProcessingInstanceDispatcherWithWebhookUrl : IProcessingInstanceDispatcher<DispatchData>
{
    private readonly HttpClient _client;

    public ProcessingInstanceDispatcherWithWebhookUrl(IHttpClientFactory httpClientFactory)
    {
        _client = httpClientFactory.CreateClient();
    }

    public async Task DispatchAsync(string responseId, DispatchData data)
    {
        // You send the responseId & other request parameters to the Processing Instance
        // via message queue, http call etc.

        var responseWebhookUrl = Uri.EscapeDataString(data.ResponseWebhookUrl!);

        var response = await _client.GetAsync($"https://localhost:7208/{responseId}/{responseWebhookUrl}/process");
        response.EnsureSuccessStatusCode();
    }
}
```

```csharp
internal class DispatchData
{
    public string? ResponseWebhookUrl { get; set; }
}
```

---

### 2. Processing Instance Setup

Configure the processing instance service in your backend worker/service project's `Program.cs`.

You can configure the Processing Instance with the response Webhook Url (if you know it).

Or you can send the response Webhook Url from the Client in the request.

```csharp
builder.Services.AddProcessingInstance(settings => 
{
    settings.Webhook.Urls = new[] { "https://localhost:8080/webhook/" };
});
```

```csharp
app.UseProcessingInstance();
```

Each Processing Instance can send the response to multiple webhooks.

#### Sample Processing Endpoint:

The response Webhook Url is in the request.

```csharp
app.MapGet("{responseId}/{responseWebhookUrl}/process", (string responseId, string responseWebhookUrl) =>
{
    app.Logger.LogInformation($"Instance: Received request to process ResponseId: {responseId}");

    var server = new Server
    {
        ResponseId = responseId,
        ResponseWebhookUrls = new[] { Uri.UnescapeDataString(responseWebhookUrl) },
        Exec = async () =>
        {
            app.Logger.LogInformation($"Instance: Processing request for ResponseId: {responseId}");
            var forecast = Enumerable.Range(1, 5).Select(index =>
            new WeatherForecast
            (
                DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                Random.Shared.Next(-20, 55),
                summaries[Random.Shared.Next(summaries.Length)]
            ))
            .ToArray();
            var response = new ApiResponse
            {
                ResponseId = responseId,
                Response = forecast
            };
            
            app.Logger.LogInformation($"Instance: Sending response for ResponseId: {responseId}");
            return response;
        }
    };

    var serversProcessor = app.Services.GetRequiredService<IServersProcessor>();

    // The processing happens on a thread. So, no blocking.
    serversProcessor.ProcessServerAsync(server);

    app.Logger.LogInformation($"Instance: Processing server with ResponseId: {responseId}");

    return Results.Ok(responseId);
})
.WithName("GetWeatherForecast");
```

---

## 💡 Key Benefits

- **Decoupled Throughput**: The API server never blocks on business logic execution.
- **Independent Scalability**: Scale processing worker instances independently across machines or containers.
- **Robust Failure Handling**: Retry or reroute failed processing tasks without impacting client connections.

---

## 📚 API Reference

### API Server
- `IServers`: Manages active request tracking and correlation by `ResponseId`.
- `IProcessingInstanceDispatcher`: Interface implemented to dispatch request identifiers to processing nodes.

### Processing Instance
- `IServersProcessor`: Executes server workloads asynchronously on background threads.
- `Server`: Represents the background execution unit containing `ResponseId` and `Exec` logic.

---

## 📄 License

MIT License. See [LICENSE](LICENSE) for details.