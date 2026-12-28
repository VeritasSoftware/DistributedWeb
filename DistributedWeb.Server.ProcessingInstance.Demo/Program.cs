using DistributedWeb.Server;

Console.WriteLine("Hello, from Processing Instance!");

var builder = WebApplication.CreateBuilder(args);

// DispatchAsync services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddLogging(config =>
{
    config.AddConsole();
    config.SetMinimumLevel(LogLevel.Information);
});

builder.Services.AddProcessingInstance(settings => 
{
    settings.Webhook.Urls = new[] { "https://localhost:8080/webhook/" };
});

var app = builder.Build();

app.UseProcessingInstance();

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
.WithName("GetWeatherForecast_WebhookUrl_InRequest");

app.MapGet("{responseId}/process", (string responseId, string responseWebhookUrl) =>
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

    // The processing happens on a thread. So, no blocking.
    serversProcessor.ProcessServerAsync(server);

    app.Logger.LogInformation($"Instance: Processing server with ResponseId: {responseId}");

    return Results.Ok(responseId);
})
.WithName("GetWeatherForecast_WebhookUrl_InSettings");

app.Run();

internal record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
