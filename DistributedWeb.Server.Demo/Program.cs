using DistributedWeb.Server;
using Microsoft.AspNetCore.Mvc;

Console.WriteLine("Hello, from API!");

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWebApps", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:4200") // or your React port
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddHttpClient();

builder.Services.AddScoped<IProcessingInstanceDispatcher, ProcessingInstanceDispatcher>();
builder.Services.AddScoped<IProcessingInstanceDispatcher<DispatchData>, ProcessingInstanceDispatcherWithWebhookUrl>();

// DispatchAsync services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddLogging(config =>
{
    config.AddConsole();
    config.SetMinimumLevel(LogLevel.Information);
});

var app = builder.Build();

app.UseCors("AllowWebApps");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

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

app.MapGet("weatherforecast", async ([FromServices] IProcessingInstanceDispatcher dispatcher) =>
{
    app.Logger.LogInformation("API: Received request for weather forecast.");

    var responseId = Guid.NewGuid().ToString();

    app.Logger.LogInformation($"API: Dispatching to Processing Instance with ResponseId: {responseId}");
    await dispatcher.DispatchAsync(responseId);

    app.Logger.LogInformation($"API: Returning responseId: {responseId}");
    return Results.Ok(responseId);
})
.WithName("GetWeatherForecast_WebhookUrl_InSettings");

app.Run();

internal class ProcessingInstanceDispatcher : IProcessingInstanceDispatcher
{
    private readonly HttpClient _client;

    public ProcessingInstanceDispatcher(IHttpClientFactory httpClientFactory)
    {
        _client = httpClientFactory.CreateClient();
    }

    public async Task DispatchAsync(string responseId)
    {
        // You send the responseId & other request parameters to the Processing Instance
        // via message queue, http call etc.
        var response = await _client.GetAsync($"https://localhost:7208/{responseId}/process");
        response.EnsureSuccessStatusCode();
    }
}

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

internal record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

internal class DispatchData
{
    public string? ResponseWebhookUrl { get; set; }
}