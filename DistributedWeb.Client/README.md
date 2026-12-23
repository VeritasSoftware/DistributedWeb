# Distributed Web .NET Client (`DistributedWeb.Client`)

[![NuGet](https://img.shields.io/badge/NuGet-DistributedWeb.Client-blue)](https://www.nuget.org/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

`DistributedWeb.Client` is the official .NET client library for the **Distributed Web Architecture**. It enables your .NET backend or client applications to make asynchronous, non-blocking requests to a distributed web API and handle responses efficiently via callbacks when processing completes.

---

## 🌟 How It Works

1. **Non-Blocking Initiation**: The client registers a request with a unique `RequestId`, providing an `Exec` function (to call the API) and an `OnCompleted` callback (to handle the eventual response).
2. **Asynchronous Processing**: The API offloads heavy processing to a separate processing instance, freeing up server throughput.
3. **Webhook**: Once processing finishes, the result is sent back to the client via webhook/notification, and `DistributedWeb.Client` triggers the `OnCompleted` delegate automatically.

---

## 📦 Installation

Install the package via NuGet:

```bash
dotnet add package DistributedWeb.Client
```

---

## 🚀 Quick Start

### 1. Service Registration

Register the client services in your `Program.cs` file:

```csharp
builder.Services.AddClient(settings =>
{
    settings.WebhookUrl = "http://localhost:8080/receiver/";
});
```

And configure the middleware:

```csharp
app.UseClient();
```

---

### 2. Making a Distributed Client Request

Here is how to construct and add a `Client` request using `IClients`:

```csharp
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

var clients = host.Services.GetRequiredService<IClients>();

var requestId = Guid.NewGuid();

var client = new Client
{
    RequestId = requestId.ToString(),
    Exec = async () =>
    {
        // 1. Call the server API to initiate the request (returns responseId)
        using var httpClient = new HttpClient();
        Console.WriteLine($"Executing request with RequestId: {requestId}");
        
        var response = await httpClient.GetAsync("https://localhost:7062/weatherforecast");
        var responseContent = await response.Content.ReadAsStringAsync();
        
        Console.WriteLine($"Response received for RequestId: {requestId}, Response: {responseContent}");
        
        var result = JsonSerializer.Deserialize<string>(responseContent);
        return result;
    },
    OnCompleted = async (apiResponse) =>
    {
        // 2. Handle the completed response asynchronously when received via webhook
        var options = new JsonSerializerOptions
        {
            WriteIndented = true
        };
        
        Console.WriteLine($"OnCompleted... ResponseId: {apiResponse.ResponseId}, Response: {JsonSerializer.Serialize(apiResponse.Response, options)}");
        
        await Task.CompletedTask;
    }
};

Console.WriteLine($"Adding client with RequestId: {client.RequestId}");
clients.Add(client);
```

---

## 💡 Advantages

- **Non-Blocking Architecture**: The client does not block threads waiting synchronously for backend processing to finish.
- **Concurrent Request Management**: Easily manage multiple concurrent requests mapped by unique identifiers.
- **Seamless Integration**: Designed natively for .NET dependency injection and ASP.NET Core pipelines.

---

## 📚 API Reference

### `Client` Class
- `RequestId`: Unique string identifier correlating the request and response.
- `Exec`: Asynchronous delegate function responsible for making the initial API call.
- `OnCompleted`: Asynchronous callback delegate invoked when the processing instance finishes and returns the response.

### `IClients` Interface
- `Add(Client client)`: Registers a client request to be tracked and executed.

---

## 📄 License

MIT License. See [LICENSE](LICENSE) for details.
