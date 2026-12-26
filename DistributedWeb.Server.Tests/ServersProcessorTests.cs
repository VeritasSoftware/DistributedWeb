using Moq;

namespace DistributedWeb.Server.Tests
{
    public class ServersProcessorTests
    {       
        [Fact]
        public async Task ProcessThreadAsync_Success()
        {
            var httpSenderMock = new Mock<IHttpSender>();
            httpSenderMock.Setup(x => x.SendAsync(It.IsAny<ApiResponse>()))
                           .Returns(Task.CompletedTask);

            var responseId = Guid.NewGuid().ToString();

            var server = new Server
            {
                ResponseId = responseId,
                Exec = async () =>
                {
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

                    return response;
                }
            };

            var serversProcessor = new ServersProcessor(httpSenderMock.Object);

            serversProcessor.OnProcessingThreadCompleted += async apiResponse =>
            {
                Assert.Equal(responseId, apiResponse.ResponseId);
                Assert.Equal(5, ((WeatherForecast[])apiResponse.Response!).Count());
            };

            await serversProcessor.ProcessThreadAsync(server);
        }

        string[] summaries = new[]
        {
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        };
    }

    internal record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
    {
        public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
    }
}
