using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace StockManagement.Services
{
    public interface IRabbitMQService
    {
        Task PublishAsync<T>(string exchangeName, string routingKey, T message);
        Task PublishEventAsync(string eventType, object data, string entityType = "", int? entityId = null);
        void StartConsumer(string queueName, Func<string, Task> messageHandler);
        void StopConsumer(string queueName);
        void DeclareAndBindQueue(string queueName, string exchangeName, string routingKey = "#");
    }

    public class RabbitMQService : IRabbitMQService, IDisposable
    {
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly ILogger<RabbitMQService> _logger;
        private readonly Dictionary<string, AsyncEventingBasicConsumer> _consumers;

        public RabbitMQService(ILogger<RabbitMQService> logger, IConfiguration configuration)
        {
            _logger = logger;
            _consumers = new Dictionary<string, AsyncEventingBasicConsumer>();

            var factory = new ConnectionFactory()
            {
                HostName = configuration.GetValue<string>("RabbitMQ:HostName") ?? "localhost",
                Port = configuration.GetValue<int>("RabbitMQ:Port", 5672),
                UserName = configuration.GetValue<string>("RabbitMQ:UserName") ?? "guest",
                Password = configuration.GetValue<string>("RabbitMQ:Password") ?? "guest",
                VirtualHost = configuration.GetValue<string>("RabbitMQ:VirtualHost") ?? "/",
                DispatchConsumersAsync = true,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
            };

            // Retry logic: essayer de se connecter jusqu'à 10 fois avec délai progressif
            var retryCount = 0;
            var maxRetries = 10;
            var retryDelay = 2000; // ms

            while (retryCount < maxRetries)
            {
                try
                {
                    _logger.LogInformation("Attempting to connect to RabbitMQ (attempt {Attempt}/{MaxRetries})...",
                        retryCount + 1, maxRetries);

                    _connection = factory.CreateConnection();
                    _channel = _connection.CreateModel();

                    // Déclarer les exchanges
                    DeclareExchanges();

                    _logger.LogInformation("RabbitMQ connection established successfully");
                    break;
                }
                catch (Exception ex)
                {
                    retryCount++;
                    if (retryCount >= maxRetries)
                    {
                        _logger.LogError(ex, "Failed to establish RabbitMQ connection after {MaxRetries} attempts", maxRetries);
                        throw;
                    }

                    _logger.LogWarning("Failed to connect to RabbitMQ (attempt {Attempt}/{MaxRetries}). Retrying in {Delay}ms...",
                        retryCount, maxRetries, retryDelay);

                    Thread.Sleep(retryDelay);
                    retryDelay = Math.Min(retryDelay * 2, 30000); // Backoff exponentiel, max 30s
                }
            }
        }

        private void DeclareExchanges()
        {
            // Exchange principal pour les événements du système
            _channel.ExchangeDeclare(
                exchange: "stock.events",
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false
            );

            // Exchange pour les notifications temps réel
            _channel.ExchangeDeclare(
                exchange: "stock.notifications",
                type: ExchangeType.Fanout,
                durable: true,
                autoDelete: false
            );

            // Exchange pour les alertes
            _channel.ExchangeDeclare(
                exchange: "stock.alerts",
                type: ExchangeType.Direct,
                durable: true,
                autoDelete: false
            );

            _logger.LogInformation("RabbitMQ exchanges declared successfully");
        }

        public void DeclareAndBindQueue(string queueName, string exchangeName, string routingKey = "#")
        {
            try
            {
                // Déclarer la queue
                _channel.QueueDeclare(
                    queue: queueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null
                );

                // Binder la queue à l'exchange
                _channel.QueueBind(
                    queue: queueName,
                    exchange: exchangeName,
                    routingKey: routingKey
                );

                _logger.LogInformation("Queue '{Queue}' declared and bound to exchange '{Exchange}' with routing key '{RoutingKey}'",
                    queueName, exchangeName, routingKey);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to declare and bind queue '{Queue}'", queueName);
                throw;
            }
        }

        public async Task PublishAsync<T>(string exchangeName, string routingKey, T message)
        {
            try
            {
                var messageBody = JsonSerializer.Serialize(message, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                var body = Encoding.UTF8.GetBytes(messageBody);

                var properties = _channel.CreateBasicProperties();
                properties.Persistent = true;
                properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                properties.MessageId = Guid.NewGuid().ToString();
                properties.Type = typeof(T).Name;

                _channel.BasicPublish(
                    exchange: exchangeName,
                    routingKey: routingKey,
                    basicProperties: properties,
                    body: body
                );

                _logger.LogInformation("Message published to exchange '{Exchange}' with routing key '{RoutingKey}'",
                    exchangeName, routingKey);

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to publish message to exchange '{Exchange}' with routing key '{RoutingKey}'",
                    exchangeName, routingKey);
                throw;
            }
        }

        public async Task PublishEventAsync(string eventType, object data, string entityType = "", int? entityId = null)
        {
            var eventMessage = new
            {
                EventId = Guid.NewGuid(),
                EventType = eventType,
                EntityType = entityType,
                EntityId = entityId,
                Data = data,
                Timestamp = DateTime.UtcNow,
                Source = "StockManagement.API"
            };

            var routingKey = $"{entityType.ToLower()}.{eventType.ToLower()}";
            await PublishAsync("stock.events", routingKey, eventMessage);
        }

        public void StartConsumer(string queueName, Func<string, Task> messageHandler)
        {
            try
            {
                // Déclarer la queue si elle n'existe pas
                _channel.QueueDeclare(
                    queue: queueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null
                );

                var consumer = new AsyncEventingBasicConsumer(_channel);

                consumer.Received += async (model, ea) =>
                {
                    try
                    {
                        var body = ea.Body.ToArray();
                        var message = Encoding.UTF8.GetString(body);

                        _logger.LogInformation("Received message from queue '{Queue}': {Message}",
                            queueName, message);

                        await messageHandler(message);

                        // Acknowledger le message
                        _channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing message from queue '{Queue}'", queueName);

                        // Rejeter le message et le remettre en queue
                        _channel.BasicNack(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true);
                    }
                };

                _channel.BasicConsume(queue: queueName, autoAck: false, consumer: consumer);
                _consumers[queueName] = consumer;

                _logger.LogInformation("Started consumer for queue '{Queue}'", queueName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start consumer for queue '{Queue}'", queueName);
                throw;
            }
        }

        public void StopConsumer(string queueName)
        {
            if (_consumers.TryGetValue(queueName, out var consumer))
            {
                _consumers.Remove(queueName);
                _logger.LogInformation("Stopped consumer for queue '{Queue}'", queueName);
            }
        }

        public void Dispose()
        {
            try
            {
                foreach (var consumer in _consumers.Values)
                {
                    // Les consumers seront automatiquement arrêtés lors de la fermeture du channel
                }

                _channel?.Close();
                _connection?.Close();

                _logger.LogInformation("RabbitMQ connection closed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing RabbitMQ service");
            }
        }
    }

    // Modèles pour les événements
    public class StockEvent
    {
        public Guid EventId { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public int? EntityId { get; set; }
        public object Data { get; set; } = new();
        public DateTime Timestamp { get; set; }
        public string Source { get; set; } = string.Empty;
    }

    public class NotificationEvent
    {
        public Guid NotificationId { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Severity { get; set; } = "INFO";
        public Dictionary<string, object> Data { get; set; } = new();
        public DateTime Timestamp { get; set; }
        public List<int> UserIds { get; set; } = new();
    }

    public class AlertEvent
    {
        public Guid AlertId { get; set; }
        public string AlertType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Severity { get; set; } = "WARNING";
        public int? ProductId { get; set; }
        public int? SupplierId { get; set; }
        public Dictionary<string, object> Metadata { get; set; } = new();
        public DateTime Timestamp { get; set; }
        public bool RequiresAction { get; set; }
    }
}