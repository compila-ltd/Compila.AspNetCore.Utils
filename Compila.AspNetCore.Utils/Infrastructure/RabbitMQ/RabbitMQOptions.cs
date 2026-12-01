namespace Compila.AspNetCore.Utils.Infrastructure.RabbitMQ
{
    public class RabbitMQOptions
    {
        public const string RabbitMqSectionName = "RabbitMq";
        public string? HostName { get; set; }
        /// <summary>Broker port. When null, the client default (5672) is used.</summary>
        public int? Port { get; set; }
        /// <summary>Virtual host. When null or empty, the client default ("/") is used.</summary>
        public string? VirtualHost { get; set; }
        public string? UserName { get; set; }
        public string? Password { get; set; }
        /// <summary>Connection name shown in the RabbitMQ management UI.</summary>
        public string? ClientProvidedName { get; set; }
    }
}
