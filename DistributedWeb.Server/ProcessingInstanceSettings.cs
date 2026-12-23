namespace DistributedWeb.Server
{
    public class ProcessingInstanceSettings
    {
        public Webhook Webhook { get; set; } = new Webhook();
    }

    public class Webhook
    {
        public string[]? Urls { get; set; }
    }
}
