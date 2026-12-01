namespace Compila.AspNetCore.Utils.Infrastructure.RabbitMQ
{
    public class RabbitMQEventBusOptions
    {
        public string ExchangeName { get; set; } = "";
        public string? RoutingKey { get; set; }
        public bool Mandatory { get; set; }
        /// <summary>Publish messages as persistent (survive broker restarts on durable queues). Defaults to true.</summary>
        public bool Persistent { get; set; } = true;
    }
}
