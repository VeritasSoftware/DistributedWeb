# Distributed Web Architecture

Distributed Web Architecture is a `design pattern` that separates the web server from the processing of requests.

Normally, your request to an API is handled by a web server. The web server receives the request, processes it, and sends back a response.

All of this is done in a single process. The web server is responsible for handling the request, processing it, and sending back a response.

A Distributed Web API receives a request & sends it to a separate process for processing. The separate process is responsible for handling the request, processing it, and sending back a response directly to the client.

This leaves the API free to process more requests increasing the throughput.

![Distributed Web Architecture](Images/DWA.png)

The Distributed Web Client gets the response from the separate process via a web hook and fires an event to notify the client that the request has been processed.

### Advantages of Distributed Web Architecture:

- The web server (API) is not responsible for processing the request. It only receives the request and sends it to a separate process (Processing Instance) for processing.
- The separate process can be scaled independently of the web server. This means that you can have multiple instances of the separate process running, and the web server can send requests to any of them.
- The web server is free to process more requests while the separate process is processing the request. This means that the web server can handle more requests concurrently, increasing throughput.
- In case of a failure in the separate process, the web server can retry the request or send it to another instance of the separate process. This means that the web server can handle failures in the separate process without affecting the client.
- The separate process can be deployed on a different machine or in a different environment.
- The separate process can be implemented in any technology.
- The separate process can be restarted or updated without affecting the web server. This means that you can deploy new versions of the separate process without having to restart the web server.
- The separate process can be monitored and managed independently of the web server. This means that you can have different monitoring and management tools for the web server and the separate process.

You can use any other communication mechanism (e.g., http, message queues, socket etc.) to communicate between the web server and the separate process. 

The `ServersProcessor` class is responsible for processing the requests in the separate process called the `Processing Instance`.

It does the processing on a Thread, so the call to the Processing Instance finishes after kicking off the Thread.

The `ResponseId` is used to correlate the request and response. The API web server sends the request to the Processing Instance with a unique responseId. 

The Processing Instance processes the request and sends back the response with the same responseId.

The Processing Instance sends it to a `web hook` running on the client.

You can implement your own mechanism to send the ResponseId & parameters to the Processing Instance (e.g., message queue, http call, socket, shared memory etc.).

Implement interface `IProcessingInstanceDispatcher` to send your ResponseId to the Processing Instance.

### Advantages of Distributed Web Client:

- The client does not wait for the request to be processed by the API. So, the client can continue to do other work while the request is being processed.
- The client can handle multiple requests concurrently, as it does not block while waiting for a response.

## How to use Distributed Web

### API setup

Setup the Distributed Web API in your web server project by adding the following code to your `Program.cs` file:

Add a reference to the `DistributedWeb.Server` project in your web server project.

```csharp
builder.Services.AddServer();
```

```csharp
app.UseServer();
```

Sample endpoint:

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

```csharp
internal class ProcessingInstanceDispatcher : IProcessingInstanceDispatcher
{
    public async Task DispatchAsync(string responseId)
    {
        // You send the responseId & other request parameters to the Processing Instance
        // via message queue, http call etc.
        using HttpClient httpClient = new HttpClient();
        var response = await httpClient.GetAsync($"https://localhost:7208/{responseId}/process");
        response.EnsureSuccessStatusCode();
    }
}
```

### Processing instance setup

```csharp
builder.Services.AddProcessingInstance(settings => 
{
    settings.Webhook.Url = "https://localhost:8080/webhook/";
});
```

```csharp
app.UseProcessingInstance();
```

Process the request in the separate process:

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

    serversProcessor.ProcessServerAsync(server);

    app.Logger.LogInformation($"Instance: Processing server with ResponseId: {responseId}");

    return Results.Ok(responseId);
})
.WithName("GetWeatherForecast");
```
### Client setup

Add a reference to the `DistributedWeb.Client` project in your client project.

Setup the Distributed Web Client in your client project by adding the following code to your `Program.cs` file:

```csharp
builder.Services.AddClient();
```

```csharp
app.UseClient();
```

Make a client request:

```csharp
var clients = host.Services.GetRequiredService<IClients>();

var _requestId = Guid.NewGuid();

var client = new Client
{
    RequestId = _requestId.ToString(),
    Exec = async () =>
    {
        // Call the server API to get the response for the requestId
        using var client = new HttpClient();
        Console.WriteLine($"Executing request with RequestId: {_requestId.ToString()}");
        var response = await client.GetAsync($"https://localhost:7062/weatherforecast");
        var responseContent = await response.Content.ReadAsStringAsync();
        Console.WriteLine($"Response received for RequestId: {_requestId.ToString()}, Response: {responseContent}");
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

Console.WriteLine($"Adding client with RequestId: {client.RequestId}");

clients.Add(client);
```

### ReactJS client setup

#### Create Webhook Server

Add package `ts-distributedweb-client-webhook` to your Webhook server project.

Then, start the server.

[Sample](/react-distributedweb-client-demo/webhook)

#### Create ReactJS component

Add package `ts-distributedweb-client` to your ReactJS project.

To use the client, write code like below in your `component`:

```typescript
import {Client, MyClientProcessor} from 'ts-distributedweb-client';

import { getWeatherForecast } from '../services/weatherService';
import { eventSource } from '../globals';
```

```typescript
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

[Sample](/react-distributedweb-client-demo/client)

### Angular client setup

#### Create Webhook Server

Add package `ts-distributedweb-client-webhook` to your Webhook server project.

Then, start the server.

[Sample](/angular-distributedweb-client-demo/webhook)

#### Create Angular component

Add package `ts-distributedweb-client` to your ReactJS project.

To use the client, write code like below in your `component`:

```typescript
import { Client, MyClientProcessor } from 'ts-distributedweb-client';

import { WeatherForecast } from '../../models/WeatherForecast'
import { WeatherService } from '../../services/weather-service.service';
import { eventSource } from '../../globals';
```

```typescript
forecast = signal<WeatherForecast[]>([]);

myClientProcessor?: MyClientProcessor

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

        if (this.myClientProcessor)
            this.myClientProcessor.addClient(client);      
    } catch (err) {
        console.log('Failed to fetch weather data', err);
    } finally {
    }
}
```

[Sample](/angular-distributedweb-client-demo/client)

## Screenshots

### Client

![Client](Images/Client.png)

### ReactJS Client

![ReactJS Client](Images/ReactJSClient.png)

### Angular Client

![Angular Client](Images/AngularClient.png)

### API

![API](Images/Server.png)

### Processing Instance

![Processing Instance](Images/ProcessingInstance.png)

## Sample Azure based system

![Azure](Images/Azure.png)

## Sample ReactJS based system

![ReactJS](Images/ReactJS.png)

## Sample Angular based system

![Angular](Images/Angular.png)