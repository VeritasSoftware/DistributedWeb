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

// DispatchAsync services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddLogging(config =>
{
    config.AddConsole();
    config.SetMinimumLevel(LogLevel.Information);
});

builder.Services.AddServer();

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

app.UseServer();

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

app.Run();

internal record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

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