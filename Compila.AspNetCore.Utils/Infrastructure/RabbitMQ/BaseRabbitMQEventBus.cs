using System.Text.Json;

using RabbitMQ.Client;

namespace Compila.AspNetCore.Utils.Infrastructure.RabbitMQ
{
    /// <summary>
    /// Publishes events as JSON (System.Text.Json, runtime type) to the configured exchange.
    /// </summary>
    public class BaseRabbitMQEventBus : IEventBus
    {
        private readonly IRabbitMQConnection _rabbitMQConnection;
        private readonly RabbitMQEventBusOptions _options;

        public BaseRabbitMQEventBus(IRabbitMQConnection rabbitMQConnection, RabbitMQEventBusOptions options)
        {
            ArgumentNullException.ThrowIfNull(rabbitMQConnection);
            ArgumentNullException.ThrowIfNull(options);

            _rabbitMQConnection = rabbitMQConnection;
            _options = options;
        }

        public virtual async Task PublishAsync(BaseEvent @event, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(@event);

            await using var channel = await _rabbitMQConnection.Connection.CreateChannelAsync(cancellationToken: cancellationToken);

            var body = SerializeEvent(@event);
            var properties = CreateBasicProperties(@event);

            await channel.BasicPublishAsync(
                exchange: _options.ExchangeName,
                routingKey: _options.RoutingKey ?? string.Empty,
                mandatory: _options.Mandatory,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);
        }

        protected virtual byte[] SerializeEvent(BaseEvent @event) =>
            JsonSerializer.SerializeToUtf8Bytes(@event, @event.GetType());

        protected virtual BasicProperties CreateBasicProperties(BaseEvent @event) => new()
        {
            ContentType = "application/json",
            DeliveryMode = _options.Persistent ? DeliveryModes.Persistent : DeliveryModes.Transient,
            MessageId = @event.Id.ToString(),
            Type = @event.GetType().Name,
            Timestamp = new AmqpTimestamp(ToUnixTimeSeconds(@event.CreatedDate)),
        };

        private static long ToUnixTimeSeconds(DateTime date) =>
            new DateTimeOffset(date.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(date, DateTimeKind.Utc) : date).ToUnixTimeSeconds();
    }
}
