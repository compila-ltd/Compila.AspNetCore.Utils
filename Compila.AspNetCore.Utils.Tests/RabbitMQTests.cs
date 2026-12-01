using Compila.AspNetCore.Utils.Infrastructure.RabbitMQ;

using RabbitMQ.Client;

namespace Compila.AspNetCore.Utils.Tests;

public class RabbitMQTests
{
	private sealed record OrderCreated(string OrderNumber) : BaseEvent;

	private sealed class NoConnection : IRabbitMQConnection
	{
		public IConnection Connection => throw new InvalidOperationException("Not connected.");
	}

	private sealed class InspectableEventBus(RabbitMQEventBusOptions options) : BaseRabbitMQEventBus(new NoConnection(), options)
	{
		public BasicProperties Properties(BaseEvent @event) => CreateBasicProperties(@event);
		public byte[] Body(BaseEvent @event) => SerializeEvent(@event);
	}

	[Fact]
	public void ConnectionFactory_MapsOptions()
	{
		var factory = RabbitMQConnection.CreateConnectionFactory(new RabbitMQOptions
		{
			HostName = "rabbit",
			Port = 5673,
			VirtualHost = "sandia",
			UserName = "user",
			Password = "pass",
			ClientProvidedName = "SandiaPOS",
		});

		Assert.Equal("rabbit", factory.HostName);
		Assert.Equal(5673, factory.Port);
		Assert.Equal("sandia", factory.VirtualHost);
		Assert.Equal("user", factory.UserName);
		Assert.Equal("pass", factory.Password);
		Assert.Equal("SandiaPOS", factory.ClientProvidedName);
	}

	[Fact]
	public void ConnectionFactory_DefaultsWhenOptional()
	{
		var factory = RabbitMQConnection.CreateConnectionFactory(new RabbitMQOptions { HostName = "rabbit" });

		Assert.Equal(AmqpTcpEndpoint.UseDefaultPort, factory.Port);
		Assert.Equal("/", factory.VirtualHost);
		Assert.Equal(ConnectionFactory.DefaultUser, factory.UserName);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData(" ")]
	public void ConnectionFactory_MissingHostName_Throws(string? hostName)
	{
		Assert.ThrowsAny<ArgumentException>(() => RabbitMQConnection.CreateConnectionFactory(new RabbitMQOptions { HostName = hostName }));
	}

	[Fact]
	public void EventBus_SerializesRuntimeTypeAndSetsProperties()
	{
		var bus = new InspectableEventBus(new RabbitMQEventBusOptions { ExchangeName = "orders" });
		BaseEvent @event = new OrderCreated("SO-1");

		var json = System.Text.Encoding.UTF8.GetString(bus.Body(@event));
		Assert.Contains("\"OrderNumber\":\"SO-1\"", json);
		Assert.Contains(@event.Id.ToString(), json);

		var properties = bus.Properties(@event);
		Assert.Equal("application/json", properties.ContentType);
		Assert.Equal(DeliveryModes.Persistent, properties.DeliveryMode);
		Assert.Equal(@event.Id.ToString(), properties.MessageId);
		Assert.Equal(nameof(OrderCreated), properties.Type);
		Assert.Equal(new DateTimeOffset(@event.CreatedDate).ToUnixTimeSeconds(), properties.Timestamp.UnixTime);
	}

	[Fact]
	public void EventBus_TransientWhenConfigured()
	{
		var bus = new InspectableEventBus(new RabbitMQEventBusOptions { Persistent = false });

		Assert.Equal(DeliveryModes.Transient, bus.Properties(new OrderCreated("SO-2")).DeliveryMode);
	}
}
