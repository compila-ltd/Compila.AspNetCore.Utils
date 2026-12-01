using RabbitMQ.Client;

namespace Compila.AspNetCore.Utils.Infrastructure.RabbitMQ
{
    public sealed class RabbitMQConnection : IRabbitMQConnection, IDisposable, IAsyncDisposable
    {
        public IConnection Connection { get; }

        /// <summary>
        /// Connects synchronously. Prefer <see cref="CreateAsync(RabbitMQOptions, CancellationToken)"/>.
        /// </summary>
        public RabbitMQConnection(RabbitMQOptions options)
            : this(CreateConnectionAsync(options, CancellationToken.None).GetAwaiter().GetResult())
        {
        }

        private RabbitMQConnection(IConnection connection) => Connection = connection;

        public static async Task<RabbitMQConnection> CreateAsync(RabbitMQOptions options, CancellationToken cancellationToken = default) =>
            new(await CreateConnectionAsync(options, cancellationToken).ConfigureAwait(false));

        internal static ConnectionFactory CreateConnectionFactory(RabbitMQOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentException.ThrowIfNullOrWhiteSpace(options.HostName, $"{nameof(options)}.{nameof(options.HostName)}");

            var factory = new ConnectionFactory
            {
                HostName = options.HostName,
            };

            if (options.Port is int port)
                factory.Port = port;

            if (!string.IsNullOrEmpty(options.VirtualHost))
                factory.VirtualHost = options.VirtualHost;

            if (!string.IsNullOrEmpty(options.UserName))
                factory.UserName = options.UserName;

            if (!string.IsNullOrEmpty(options.Password))
                factory.Password = options.Password;

            if (!string.IsNullOrEmpty(options.ClientProvidedName))
                factory.ClientProvidedName = options.ClientProvidedName;

            return factory;
        }

        private static Task<IConnection> CreateConnectionAsync(RabbitMQOptions options, CancellationToken cancellationToken) =>
            CreateConnectionFactory(options).CreateConnectionAsync(cancellationToken);

        public void Dispose() => Connection.Dispose();

        public ValueTask DisposeAsync() => Connection.DisposeAsync();
    }
}
