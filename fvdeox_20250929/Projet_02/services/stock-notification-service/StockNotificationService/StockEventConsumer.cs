using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace StockNotificationService;

public class StockEventConsumer : BackgroundService
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<StockEventConsumer> _logger;

    public StockEventConsumer(ILogger<StockEventConsumer> logger)
    {
        _logger = logger;

        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost",
            Port = int.Parse(Environment.GetEnvironmentVariable("RABBITMQ_PORT") ?? "5672"),
            UserName = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "admin",
            Password = Environment.GetEnvironmentVariable("RABBITMQ_PASS") ?? "secret"
        };

        // 🔁 Tentatives de connexion avec retries
        const int maxRetries = 10;
        int attempt = 0;
        while (true)
        {
            try
            {
                attempt++;
                _logger.LogInformation("Tentative de connexion à RabbitMQ ({Attempt}/{Max})...", attempt, maxRetries);

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _logger.LogInformation("Connecté à RabbitMQ !");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Impossible de se connecter à RabbitMQ : {Message}", ex.Message);

                if (attempt >= maxRetries)
                {
                    _logger.LogError("Échec après {Max} tentatives, arrêt du service.", maxRetries);
                    throw;
                }

                Thread.Sleep(5000); // attendre 5 secondes avant de réessayer
            }
        }

        // 📦 Déclaration de l’exchange et de la queue
        _channel.ExchangeDeclare("stock.events", ExchangeType.Topic, durable: true);
        _channel.QueueDeclare("stock.notifications", durable: true, exclusive: false, autoDelete: false);

        // 🔗 Liaison de la queue à l’exchange
        _channel.QueueBind("stock.notifications", "stock.events", "stock.changed");
        _channel.QueueBind("stock.notifications", "stock.events", "product.created");
        _channel.QueueBind("stock.notifications", "stock.events", "product.deleted");

        _logger.LogInformation("📡 Stock Event Consumer initialisé avec succès.");
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = new EventingBasicConsumer(_channel);

        consumer.Received += (model, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                var routingKey = ea.RoutingKey;

                _logger.LogInformation("Message reçu avec routing key : {RoutingKey}", routingKey);

                switch (routingKey)
                {
                    case "stock.changed":
                        HandleStockChanged(message);
                        break;
                    case "product.created":
                        HandleProductCreated(message);
                        break;
                    case "product.deleted":
                        HandleProductDeleted(message);
                        break;
                }

                _channel.BasicAck(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du traitement du message");
                _channel.BasicNack(ea.DeliveryTag, false, true);
            }
        };

        _channel.BasicConsume(queue: "stock.notifications", autoAck: false, consumer: consumer);

        _logger.LogInformation("Consommation de messages démarrée sur la queue : stock.notifications");

        return Task.CompletedTask;
    }

    private void HandleStockChanged(string message)
    {
        var data = JsonSerializer.Deserialize<JsonElement>(message);
        var productId = data.GetProperty("ProductId").GetInt32();
        var oldQty = data.GetProperty("OldQuantity").GetInt32();
        var newQty = data.GetProperty("NewQuantity").GetInt32();

        _logger.LogWarning("Stock changé pour le produit {ProductId} : {OldQty} → {NewQty}", productId, oldQty, newQty);

        if (newQty < 10)
        {
            _logger.LogWarning("Alerte stock bas pour le produit {ProductId} !", productId);
        }
    }

    private void HandleProductCreated(string message)
    {
        var data = JsonSerializer.Deserialize<JsonElement>(message);
        var productId = data.GetProperty("ProductId").GetInt32();
        var productName = data.GetProperty("ProductName").GetString();

        _logger.LogInformation("Nouveau produit créé : {ProductName} (ID: {ProductId})", productName, productId);
    }

    private void HandleProductDeleted(string message)
    {
        var data = JsonSerializer.Deserialize<JsonElement>(message);
        var productId = data.GetProperty("ProductId").GetInt32();
        var productName = data.GetProperty("ProductName").GetString();

        _logger.LogInformation("Produit supprimé : {ProductName} (ID: {ProductId})", productName, productId);
    }

    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }
}
