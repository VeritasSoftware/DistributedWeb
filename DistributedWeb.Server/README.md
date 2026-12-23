# Distributed Web Server & Processing Instance (`DistributedWeb.Server`)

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
builder.Services.AddServer();
```

```csharp
app.UseServer();
```

#### Sample API Endpoint & Dispatcher:
```csharp
using Microsoft.AspNetCore.Mvc;

app.MapGet("weatherforecast", async ([FromServices] IServers servers) =>
{
    app.Logger.LogInformation("API: Received request for weather forecast.");

    var responseId = Guid.NewGuid().ToString();

    app.Logger.LogInformation($"API: Adding server with ResponseId: {responseId}");
    await servers.AddAsync(responseId, new ProcessingInstanceDispatcher());

    app.Logger.LogInformation($"API: Returning response for ResponseId: {responseId}");
    return Results.Ok(responseId);
})
.WithName("GetWeatherForecast");

internal class ProcessingInstanceDispatcher : IProcessingInstanceDispatcher
{
    public async Task DispatchAsync(string responseId)
    {
        // Dispatch the responseId & parameters to your Processing Instance
        // via HTTP, Message Queues (RabbitMQ/Azure Service Bus), gRPC, Sockets, etc.
        using HttpClient httpClient = new HttpClient();
        var response = await httpClient.GetAsync($"https://localhost:7208/{responseId}/process");
        response.EnsureSuccessStatusCode();
    }
}
```

---

### 2. Processing Instance Setup

Configure the processing instance service in your backend worker/service project's `Program.cs`:

```csharp
builder.Services.AddProcessingInstance(settings => 
{
    settings.Webhook.Urls = new[] { "https://localhost:8080/webhook/" };
});
```

```csharp
app.UseProcessingInstance();
```

Each Processing Instance can send the reponse to multiple webhooks.

#### Sample Processing Endpoint:

```csharp
app.MapGet("{responseId}/process", (string responseId) =>
{
    app.Logger.LogInformation($"Instance: Received request to process ResponseId: {responseId}");

    var server = new Server
    {
        ResponseId = responseId,
        Exec = async () =>
        {
            app.Logger.LogInformation($"Instance: Processing request for ResponseId: {responseId}");
            
            // Perform heavy processing work
            var forecast = Enumerable.Range(1, 5).Select(index =>
                new WeatherForecast(
                    DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                    Random.Shared.Next(-20, 55),
                    summaries[Random.Shared.Next(summaries.Length)]
                )).ToArray();

            return new ApiResponse
            {
                ResponseId = responseId,
                Response = forecast
            };
        }
    };

    var serversProcessor = app.Services.GetRequiredService<IServersProcessor>();
    serversProcessor.ProcessServerAsync(server);

    app.Logger.LogInformation($"Instance: Processing server with ResponseId: {responseId}");
    return Results.Ok(responseId);
})
.WithName("ProcessWeatherForecast");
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
