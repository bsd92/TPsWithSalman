using Microsoft.Extensions.Logging;

namespace StockManagement.Services
{
    /// <summary>
    /// No-operation implementation of IRabbitMQService for development/testing
    /// when RabbitMQ is not available
    /// </summary>
    public class NoopRabbitMQService : IRabbitMQService
    {
        private readonly ILogger<NoopRabbitMQService> _logger;

        public NoopRabbitMQService()
        {
            // Create a logger factory for this no-op service
            using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
            _logger = loggerFactory.CreateLogger<NoopRabbitMQService>();
        }

        public async Task PublishAsync<T>(string exchangeName, string routingKey, T message)
        {
            _logger.LogDebug("NoopRabbitMQService: Would publish message to exchange '{Exchange}' with routing key '{RoutingKey}': {Message}",
                exchangeName, routingKey, System.Text.Json.JsonSerializer.Serialize(message));
            await Task.CompletedTask;
        }

        public async Task PublishEventAsync(string eventType, object data, string entityType = "", int? entityId = null)
        {
            _logger.LogDebug("NoopRabbitMQService: Would publish event '{EventType}' for {EntityType} {EntityId}",
                eventType, entityType, entityId);
            await Task.CompletedTask;
        }

        public void StartConsumer(string queueName, Func<string, Task> messageHandler)
        {
            _logger.LogDebug("NoopRabbitMQService: Would start consumer for queue '{Queue}'", queueName);
        }

        public void StopConsumer(string queueName)
        {
            _logger.LogDebug("NoopRabbitMQService: Would stop consumer for queue '{Queue}'", queueName);
        }

        public void DeclareAndBindQueue(string queueName, string exchangeName, string routingKey = "#")
        {
            _logger.LogDebug("NoopRabbitMQService: Would declare and bind queue '{Queue}' to exchange '{Exchange}' with routing key '{RoutingKey}'",
                queueName, exchangeName, routingKey);
        }

        public void Dispose()
        {
            _logger.LogDebug("NoopRabbitMQService: Disposed");
        }
    }
}