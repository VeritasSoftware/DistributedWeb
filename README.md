# Distributed Web Architecture

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![NuGet](https://img.shields.io/badge/NuGet-DistributedWeb-blue)](https://www.nuget.org/)
[![NPM](https://img.shields.io/badge/NPM-ts--distributedweb--client-red)](https://www.npmjs.com/)

**Distributed Web Architecture** is a high-performance design pattern that separates the API web server from heavy backend request processing, maximizing throughput, scalability, and fault tolerance.

---

## 📖 Table of Contents

- [Overview](#-overview)
- [Key Advantages](#-key-advantages)
- [System Setup Guide](#-system-setup-guide)
  - [1. API Setup (.NET)](#1-api-setup-net)
  - [2. Processing Instance Setup (.NET)](#2-processing-instance-setup-net)
  - [3. Client Setup (.NET)](#3-client-setup-net)
  - [4. ReactJS Client Setup](#4-reactjs-client-setup)
  - [5. Angular Client Setup](#5-angular-client-setup)
- [Architecture Diagrams & Screenshots](#-architecture-diagrams--screenshots)

---

## 🔍 Overview

Normally, a traditional web request to an API is handled entirely within a single process: the web server receives, processes, and responds to the request synchronously.

In a **Distributed Web Architecture**:
1. The **API Web Server** receives the request and immediately dispatches it to a separate **Processing Instance** (via HTTP, message queues, sockets, shared memory etc.).
2. The API is instantly freed up to accept and handle more incoming requests, dramatically increasing concurrency and system throughput.
3. The separate **Processing Instance** handles the heavy lifting on a background thread and sends the completed response directly back to the client via a **Webhook** and **Server-Sent Events (SSE)**.

![Distributed Web Architecture](Images/distributed_web_architecture.gif)

[Table of Contents](#-table-of-contents)

---

## 🌟 Key Advantages

### Distributed Web Architecture
- **Maximized Throughput**: The API server never blocks on heavy business logic; it only dispatches and returns.
- **Independent Scaling**: Scale processing instances up or down independently based on computational load.
- **Fault Isolation & Retries**: If a processing instance fails, the API can retry or route the request to a healthy instance without affecting the client connection.
- **Technology Agnostic**: Processing instances can be written in any language or technology stack.
- **Zero-Downtime Updates**: Restart or deploy new versions of processing instances without restarting the API web server.

### Distributed Web Client
- **Non-Blocking Execution**: Clients do not block while waiting for backend processing to complete.
- **Concurrent Request Handling**: Clients can fire multiple asynchronous requests simultaneously and handle responses as they arrive via webhooks/SSE.

[Table of Contents](#-table-of-contents)

---

## 🚀 System Setup Guide 

### 1. API Setup (.NET)

Add a reference to `DistributedWeb.Server` in your web server project and configure it in `Program.cs`:

```csharp
builder.Services.AddHttpClient();

builder.Services.AddScoped<IProcessingInstanceDispatcher<DispatchData>, ProcessingInstanceDispatcherWithWebhookUrl>();
```

#### Sample API Endpoint:

```csharp
app.MapGet("weatherforecast/{responseWebhookUrl}", async (string responseWebhookUrl,
                                                    [FromServices] IProcessingInstanceDispatcher<DispatchData> dispatcher) =>
{
    app.Logger.LogInformation("API: Received request for weather forecast.");

    var responseId = Guid.NewGuid().ToString();

    app.Logger.LogInformation($"API: Dispatching to Processing Instance with ResponseId: {responseId}");
    var dispatchData = new DispatchData
    {
        ResponseWebhookUrl = Uri.UnescapeDataString(responseWebhookUrl)
    };

    await dispatcher.DispatchAsync(responseId, dispatchData);

    app.Logger.LogInformation($"API: responseId: {responseId}");
    return Results.Ok(responseId);
})
.WithName("GetWeatherForecast_WebhookUrl_InRequest");
```

#### Dispatcher Implementation:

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

[Table of Contents](#-table-of-contents)

---

### 2. Processing Instance Setup (.NET)

You can configure the Processing Instance with the response Webhook Url (if you know it).

Or you can send the response Webhook Url from the Client in the request.

Configure the processing instance service:

```csharp
builder.Services.AddProcessingInstance(settings => 
{
    // if you know the Url of the Response Webhook.
    settings.Webhook.Urls = new[] { "https://localhost:8080/webhook/" };
});
```

```csharp
app.UseProcessingInstance();
```

Each Processing Instance can send the response to multiple webhooks.

#### Process Request in Separate Process:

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

[Table of Contents](#-table-of-contents)

---

### 3. Client Setup (.NET)

Add a reference to `DistributedWeb.Client` in your .NET client project:

```csharp
builder.Services.AddClient(settings =>
{
    settings.WebhookUrlRoute = "/webhook";
});
```

```csharp
app.UseClient();
```

#### Making a Request:

Either configure the Processing Instance with the response Webhook Url or send the Url from the client.

```csharp
var clients = host.Services.GetRequiredService<IClients>();

var requestId = Guid.NewGuid();

var responseWebhookUrl = "https://localhost:7210/webhook";

var client = new Client
{
    RequestId = requestId.ToString(),
    Exec = async () =>
    {
        // Call the server API to get the response for the requestId
        using var client = new HttpClient();
        Console.WriteLine($"Executing request with RequestId: {requestId.ToString()}");
        // Sending the response Webhook Url in the request
        var response = await client.GetAsync($"https://localhost:7062/weatherforecast/{Uri.EscapeDataString(responseWebhookUrl)}");
        var responseContent = await response.Content.ReadAsStringAsync();
        Console.WriteLine($"Response received for RequestId: {requestId.ToString()}, Response: {responseContent}");
        var result = JsonSerializer.Deserialize<string>(responseContent);
        return result;
    },
    OnCompleted = async (apiResponse) =>
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true
        };
        Console.WriteLine($"OnCompleted...ResponseId: {apiResponse.ResponseId}, Response: {JsonSerializer.Serialize(apiResponse.Response, options)}");

        await Task.CompletedTask;
    }
};

clients.Add(client);
```

[Table of Contents](#-table-of-contents)

---

### 4. ReactJS Client Setup

1. **Install Packages**:
   - Webhook server package: `ts-distributedweb-client-webhook`
   - Client library package: `ts-distributedweb-client`

2. **React Component Implementation**:
```typescript
import { Client, MyClientProcessor } from 'ts-distributedweb-client';
import { getWeatherForecast } from '../services/weatherService';
import { eventSource } from '../globals';

let myClientProcessor: MyClientProcessor = new MyClientProcessor();
myClientProcessor.initialize(eventSource);

useEffect(() => {
    const fetchWeather = async () => {
        try {
            let requestId: string = uuidv4();

            let client: Client = {
                requestId: requestId,
                exec: async () => {
                    const res = await getWeatherForecast();
                    return res;
                },
                onCompleted: async (data: any) => {
                    console.log("Webhook data: ", data);
                    console.log("Webhook response: ", data.response);
                    setForecast(data.response);
                }
            };

            myClientProcessor.addClient(client);      
        } catch (err) {
            setError(err instanceof Error ? err.message : 'Failed to fetch weather data');
        } finally {
            setLoading(false);
        }
    };

    fetchWeather();
}, []);
```

[Table of Contents](#-table-of-contents)

---

### 5. Angular Client Setup

1. **Install Packages**:
   - Webhook server package: `ts-distributedweb-client-webhook`
   - Client library package: `ts-distributedweb-client`

2. **Angular Component Implementation**:
```typescript
import { Client, MyClientProcessor } from 'ts-distributedweb-client';
import { WeatherForecast } from '../../models/WeatherForecast';
import { WeatherService } from '../../services/weather-service.service';
import { eventSource } from '../../globals';

forecast = signal<WeatherForecast[]>([]);
myClientProcessor?: MyClientProcessor;

ngOnInit(): void {
    if (isPlatformBrowser(this.platformId) && eventSource) {
        this.myClientProcessor = new MyClientProcessor();
        this.myClientProcessor.initialize(eventSource);
    }  
    
    try {
        let requestId: string = uuidv4();

        let client: Client = {
            requestId: requestId,
            exec: async () => {
                const res = await this.weatherService.getWeatherForecast();
                return res;
            },
            onCompleted: async (data: any) => {
                console.log("Webhook data: ", data);
                console.log("Webhook response: ", data.response);
                this.forecast.set(data.response);
            }
        };

        if (this.myClientProcessor) {
            this.myClientProcessor.addClient(client);      
        }
    } catch (err) {
        console.log('Failed to fetch weather data', err);
    }
}
```

[Table of Contents](#-table-of-contents)

---

## 📷 Architecture Diagrams & Screenshots

### Architecture & Systems

**Azure Deployment**: 

![Azure](Images/Azure.png)

**ReactJS System**: 

![ReactJS](Images/ReactJS.png)

**Angular System**: 

![Angular](Images/Angular.png)

### Component Screenshots

**Client**: 

![Client](Images/Client.png)

**ReactJS Client**: 

![ReactJS Client](Images/ReactJSClient.png)

**Angular Client**: 

![Angular Client](Images/AngularClient.png)

**API Server**: 

![API](Images/Server.png)

**Processing Instance**: 

![Processing Instance](Images/ProcessingInstance.png)

[Table of Contents](#-table-of-contents)

---

## 📄 License

Distributed under the MIT License. See [LICENSE](LICENSE) for more information.

[Table of Contents](#-table-of-contents)