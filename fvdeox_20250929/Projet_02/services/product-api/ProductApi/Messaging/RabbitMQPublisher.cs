using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace ProductApi.Messaging;

public class RabbitMQPublisher : IMessagePublisher, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<RabbitMQPublisher> _logger;

    public RabbitMQPublisher(RabbitMQConfig config, ILogger<RabbitMQPublisher> logger)
    {
        _logger = logger;

        var factory = new ConnectionFactory
        {
            HostName = config.Host,
            Port = config.Port,
            UserName = config.Username,
            Password = config.Password
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        // Declare exchange
        _channel.ExchangeDeclare(
            exchange: "stock.events",
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false);

        _logger.LogInformation("RabbitMQ Publisher initialized");
    }

    public void PublishStockChanged(int productId, int oldQuantity, int newQuantity)
    {
        var message = new
        {
            ProductId = productId,
            OldQuantity = oldQuantity,
            NewQuantity = newQuantity,
            Timestamp = DateTime.UtcNow
        };

        PublishMessage("stock.changed", message);
        _logger.LogInformation("Published stock changed event for product {ProductId}", productId);
    }

    public void PublishProductCreated(int productId, string productName)
    {
        var message = new
        {
            ProductId = productId,
            ProductName = productName,
            Timestamp = DateTime.UtcNow
        };

        PublishMessage("product.created", message);
        _logger.LogInformation("Published product created event for {ProductName}", productName);
    }

    public void PublishProductDeleted(int productId, string productName)
    {
        var message = new
        {
            ProductId = productId,
            ProductName = productName,
            Timestamp = DateTime.UtcNow
        };

        PublishMessage("product.deleted", message);
        _logger.LogInformation("Published product deleted event for {ProductName}", productName);
    }

    private void PublishMessage(string routingKey, object message)
    {
        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        var properties = _channel.CreateBasicProperties();
        properties.Persistent = true;
        properties.ContentType = "application/json";

        _channel.BasicPublish(
            exchange: "stock.events",
            routingKey: routingKey,
            basicProperties: properties,
            body: body);
    }

    public void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
    }
}
