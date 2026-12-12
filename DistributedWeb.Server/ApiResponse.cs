using System.Text.Json.Serialization;

namespace DistributedWeb.Server
{
    public class ApiResponse
    {
        [JsonPropertyName("responseId")]
        public string ResponseId { get; set; } = string.Empty;
        [JsonPropertyName("response")]
        public object? Response { get; set; } = null;
    }
}
