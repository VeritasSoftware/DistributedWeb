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
builder.Services.AddServer();
```

```csharp
app.UseServer();
```

#### Sample API Endpoint:

```csharp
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
```

#### Dispatcher Implementation:

```csharp
internal class ProcessingInstanceDispatcher : IProcessingInstanceDispatcher
{
    public async Task DispatchAsync(string responseId)
    {
        // Send the responseId and parameters to the Processing Instance 
        // via HTTP, Message Queue, gRPC, Sockets, etc.
        using HttpClient httpClient = new HttpClient();
        var response = await httpClient.GetAsync($"https://localhost:7208/{responseId}/process");
        response.EnsureSuccessStatusCode();
    }
}
```

[Table of Contents](#-table-of-contents)

---

### 2. Processing Instance Setup (.NET)

Configure the processing instance service:

```csharp
builder.Services.AddProcessingInstance(settings => 
{
    settings.Webhook.Urls = new[] { "https://localhost:7210/webhook/" };
});
```

```csharp
app.UseProcessingInstance();
```

Each Processing Instance can send the reponse to multiple webhooks.

#### Process Request in Separate Process:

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

    // The processing happens on a thread. So, no blocking.
    serversProcessor.ProcessServerAsync(server);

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

```csharp
var clients = host.Services.GetRequiredService<IClients>();
var requestId = Guid.NewGuid();

var client = new Client
{
    RequestId = requestId.ToString(),
    Exec = async () =>
    {
        using var httpClient = new HttpClient();
        Console.WriteLine($"Executing request with RequestId: {requestId}");
        var response = await httpClient.GetAsync($"https://localhost:7062/weatherforecast");
        var responseContent = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<string>(responseContent);
    },
    OnCompleted = async (apiResponse) =>
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        Console.WriteLine($"OnCompleted... ResponseId: {apiResponse.ResponseId}, Response: {JsonSerializer.Serialize(apiResponse.Response, options)}");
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