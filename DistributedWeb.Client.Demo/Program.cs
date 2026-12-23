using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Text.Json;
using DistributedWeb.Client;

Console.WriteLine("Hello, from Client!");

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddClient(settings =>
{
    settings.WebhookUrl = "http://localhost:8080/receiver/";
});

var host = builder.Build();

host.UseClient();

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

_requestId = Guid.NewGuid();

client = new Client
{
    RequestId = _requestId.ToString(),
    Exec = async () =>
    {
        // Call the server API to get the response for the requestId
        using var client = new HttpClient();
        Console.WriteLine($"Executing request with RequestId: {_requestId.ToString()}");
        var response = await client.GetAsync($"https://localhost:7236/weatherforecast");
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

// Run the host
await host.RunAsync();