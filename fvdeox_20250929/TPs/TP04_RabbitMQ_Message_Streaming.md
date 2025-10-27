# TP04 : RabbitMQ - Message Streaming
-------------------------------------

**Objectif:** Implémenter la communication asynchrone avec RabbitMQ

**Durée:** 1 jour (7 heures)

**Ce que vous allez construire:** Un système de messaging pour gérer les événements de stock

**Prérequis:** TP01, TP02 et TP03 complétés

-------------------------------------

## 1) Comprendre RabbitMQ

Dans cette section, on comprend les concepts de RabbitMQ.

**Concepts clés:**
- **Producer** = envoie des messages
- **Consumer** = reçoit des messages
- **Queue** = file d'attente qui stocke les messages
- **Exchange** = routeur qui distribue les messages aux queues
- **Binding** = lien entre exchange et queue
- **Routing Key** = clé pour router les messages

**Types d'exchanges:**
- **Direct** = routing exact par clé
- **Fanout** = broadcast à toutes les queues
- **Topic** = routing par pattern
- **Headers** = routing par headers

==> **Ce qu'on a appris:**
- RabbitMQ = message broker (courtier de messages)
- Permet communication asynchrone entre services
- Découple les producteurs des consommateurs
- AMQP = protocole de messaging

-------------------------------------

## 2) Ajouter RabbitMQ au docker-compose

Dans cette section, on ajoute RabbitMQ à notre infrastructure.

Modifiez docker-compose.yml:

```bash
cd ~/Projet_02

cat > docker-compose.yml << 'EOF'
version: '3.8'

services:
  api:
    build: ./services/inventory-api
    ports:
      - "3000:3000"
    environment:
      - NODE_ENV=development
      - DB_HOST=postgres
      - RABBITMQ_URL=amqp://admin:secret@rabbitmq:5672
    depends_on:
      - postgres
      - rabbitmq
    networks:
      - app-network

  product-api:
    build: ./services/product-api/ProductApi
    ports:
      - "5000:5000"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - RabbitMQ__Host=rabbitmq
      - RabbitMQ__Username=admin
      - RabbitMQ__Password=secret
    depends_on:
      - postgres
      - rabbitmq
    networks:
      - app-network

  rabbitmq:
    image: rabbitmq:3-management-alpine
    ports:
      - "5672:5672"    # AMQP port
      - "15672:15672"  # Management UI
    environment:
      - RABBITMQ_DEFAULT_USER=admin
      - RABBITMQ_DEFAULT_PASS=secret
    volumes:
      - rabbitmq_data:/var/lib/rabbitmq
    networks:
      - app-network
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "ping"]
      interval: 10s
      timeout: 5s
      retries: 5

  postgres:
    image: postgres:15-alpine
    environment:
      - POSTGRES_DB=stockdb
      - POSTGRES_USER=admin
      - POSTGRES_PASSWORD=secret123
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
      - ./database/init.sql:/docker-entrypoint-initdb.d/init.sql
    networks:
      - app-network

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    networks:
      - app-network

networks:
  app-network:
    driver: bridge

volumes:
  postgres_data:
  rabbitmq_data:
EOF
```

Démarrez RabbitMQ:

```bash
docker compose up -d rabbitmq
```

Attendez 15 secondes puis vérifiez:

```bash
docker compose logs rabbitmq
```

Ouvrez le Management UI:

```bash
echo "http://localhost:15672"
# Login: admin
# Password: secret
```

==> **Ce qu'on a appris:**
- Port 5672 = AMQP (protocole messaging)
- Port 15672 = Management UI (interface web)
- rabbitmq:3-management-alpine = image avec UI
- healthcheck = vérifier que le service est prêt
- Volume = persister queues et messages

-------------------------------------

## 3) Ajouter RabbitMQ à l'API .NET

Dans cette section, on intègre RabbitMQ dans l'API .NET.

Installez le package:

```bash
cd ~/Projet_02/services/product-api/ProductApi
dotnet add package RabbitMQ.Client --version 6.8.1
```

Créez le dossier Messaging:

```bash
mkdir Messaging
```

Créez RabbitMQConfig.cs:

```bash
cat > Messaging/RabbitMQConfig.cs << 'EOF'
namespace ProductApi.Messaging;

public class RabbitMQConfig
{
    public string Host { get; set; } = "localhost";
    public string Username { get; set; } = "admin";
    public string Password { get; set; } = "secret";
    public int Port { get; set; } = 5672;
}
EOF
```

Créez IMessagePublisher.cs:

```bash
cat > Messaging/IMessagePublisher.cs << 'EOF'
namespace ProductApi.Messaging;

public interface IMessagePublisher
{
    void PublishStockChanged(int productId, int oldQuantity, int newQuantity);
    void PublishProductCreated(int productId, string productName);
    void PublishProductDeleted(int productId, string productName);
}
EOF
```

Créez RabbitMQPublisher.cs:

```bash
cat > Messaging/RabbitMQPublisher.cs << 'EOF'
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
EOF
```

Modifiez Program.cs pour enregistrer RabbitMQ:

```bash
cat > Program.cs << 'EOF'
using Microsoft.EntityFrameworkCore;
using ProductApi.Data;
using ProductApi.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// Configure RabbitMQ
var rabbitConfig = new RabbitMQConfig
{
    Host = builder.Configuration["RabbitMQ:Host"] ?? "localhost",
    Username = builder.Configuration["RabbitMQ:Username"] ?? "admin",
    Password = builder.Configuration["RabbitMQ:Password"] ?? "secret",
    Port = int.Parse(builder.Configuration["RabbitMQ:Port"] ?? "5672")
};
builder.Services.AddSingleton(rabbitConfig);
builder.Services.AddSingleton<IMessagePublisher, RabbitMQPublisher>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();
EOF
```

==> **Ce qu'on a appris:**
- RabbitMQ.Client = library officielle .NET
- IConnection = connexion au serveur RabbitMQ
- IModel = channel pour envoyer/recevoir messages
- ExchangeDeclare = créer/vérifier exchange
- ExchangeType.Topic = routing par pattern (ex: stock.*)
- BasicPublish = envoyer message
- Persistent = true = message survit au redémarrage
- Singleton = une seule instance pour toute l'app

-------------------------------------

## 4) Publier des événements depuis l'API

Dans cette section, on envoie des messages quand les données changent.

Modifiez ProductsController.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Controllers/ProductsController.cs << 'EOF'
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductApi.Data;
using ProductApi.Models;
using ProductApi.Messaging;

namespace ProductApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(
        AppDbContext context,
        IMessagePublisher publisher,
        ILogger<ProductsController> logger)
    {
        _context = context;
        _publisher = publisher;
        _logger = logger;
    }

    // GET: api/products
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Product>>> GetProducts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var products = await _context.Products
            .Include(p => p.Supplier)
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(products);
    }

    // GET: api/products/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Product>> GetProduct(int id)
    {
        var product = await _context.Products
            .Include(p => p.Supplier)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        return Ok(product);
    }

    // POST: api/products
    [HttpPost]
    public async Task<ActionResult<Product>> CreateProduct(Product product)
    {
        product.CreatedAt = DateTime.Now;
        product.UpdatedAt = DateTime.Now;

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Publish event
        _publisher.PublishProductCreated(product.Id, product.Name);

        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
    }

    // PUT: api/products/5
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProduct(int id, Product product)
    {
        if (id != product.Id)
        {
            return BadRequest();
        }

        var existingProduct = await _context.Products.FindAsync(id);
        if (existingProduct == null)
        {
            return NotFound();
        }

        var oldQuantity = existingProduct.Quantity;

        existingProduct.Name = product.Name;
        existingProduct.Sku = product.Sku;
        existingProduct.Description = product.Description;
        existingProduct.SupplierId = product.SupplierId;
        existingProduct.Quantity = product.Quantity;
        existingProduct.Price = product.Price;
        existingProduct.ReorderLevel = product.ReorderLevel;
        existingProduct.Category = product.Category;
        existingProduct.IsActive = product.IsActive;
        existingProduct.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();

        // Publish event if quantity changed
        if (oldQuantity != product.Quantity)
        {
            _publisher.PublishStockChanged(product.Id, oldQuantity, product.Quantity);
        }

        return NoContent();
    }

    // DELETE: api/products/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        var productName = product.Name;

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();

        // Publish event
        _publisher.PublishProductDeleted(product.Id, productName);

        return NoContent();
    }
}
EOF
```

==> **Ce qu'on a appris:**
- Injection de dépendance de IMessagePublisher
- Publier événement après SaveChangesAsync
- Vérifier si quantité change avant publier
- Sauvegarder données avant publier événement
- Messaging asynchrone = ne bloque pas l'API

-------------------------------------

## 5) Créer un Consumer .NET

Dans cette section, on crée un service qui écoute les messages.

Créez le projet Consumer:

```bash
cd ~/Projet_02/services
mkdir stock-notification-service
cd stock-notification-service
dotnet new console -n StockNotificationService
cd StockNotificationService
```

Installez les packages:

```bash
dotnet add package RabbitMQ.Client --version 6.8.1
dotnet add package Microsoft.Extensions.Hosting --version 8.0.0
dotnet add package Microsoft.Extensions.Logging.Console --version 8.0.0
```

Créez StockEventConsumer.cs:

```bash
cat > StockEventConsumer.cs << 'EOF'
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

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        // Declare exchange
        _channel.ExchangeDeclare("stock.events", ExchangeType.Topic, durable: true);

        // Declare queue
        _channel.QueueDeclare(
            queue: "stock.notifications",
            durable: true,
            exclusive: false,
            autoDelete: false);

        // Bind queue to exchange with routing keys
        _channel.QueueBind("stock.notifications", "stock.events", "stock.changed");
        _channel.QueueBind("stock.notifications", "stock.events", "product.created");
        _channel.QueueBind("stock.notifications", "stock.events", "product.deleted");

        _logger.LogInformation("Stock Event Consumer initialized");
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

                _logger.LogInformation("Received message with routing key: {RoutingKey}", routingKey);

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

                // Acknowledge message
                _channel.BasicAck(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message");
                // Negative acknowledge - requeue
                _channel.BasicNack(ea.DeliveryTag, false, true);
            }
        };

        _channel.BasicConsume(
            queue: "stock.notifications",
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation("Started consuming messages from queue: stock.notifications");

        return Task.CompletedTask;
    }

    private void HandleStockChanged(string message)
    {
        var data = JsonSerializer.Deserialize<JsonElement>(message);
        var productId = data.GetProperty("ProductId").GetInt32();
        var oldQty = data.GetProperty("OldQuantity").GetInt32();
        var newQty = data.GetProperty("NewQuantity").GetInt32();

        _logger.LogWarning(
            "📦 Stock changed for Product {ProductId}: {OldQty} -> {NewQty}",
            productId, oldQty, newQty);

        // Ici vous pouvez: envoyer email, SMS, notification push, etc.
        if (newQty < 10)
        {
            _logger.LogWarning("⚠️  Low stock alert for Product {ProductId}!", productId);
        }
    }

    private void HandleProductCreated(string message)
    {
        var data = JsonSerializer.Deserialize<JsonElement>(message);
        var productId = data.GetProperty("ProductId").GetInt32();
        var productName = data.GetProperty("ProductName").GetString();

        _logger.LogInformation("✨ New product created: {ProductName} (ID: {ProductId})", productName, productId);
    }

    private void HandleProductDeleted(string message)
    {
        var data = JsonSerializer.Deserialize<JsonElement>(message);
        var productId = data.GetProperty("ProductId").GetInt32();
        var productName = data.GetProperty("ProductName").GetString();

        _logger.LogInformation("🗑️  Product deleted: {ProductName} (ID: {ProductId})", productName, productId);
    }

    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }
}
EOF
```

Modifiez Program.cs:

```bash
cat > Program.cs << 'EOF'
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StockNotificationService;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        services.AddHostedService<StockEventConsumer>();
    })
    .ConfigureLogging(logging =>
    {
        logging.ClearProviders();
        logging.AddConsole();
        logging.SetMinimumLevel(LogLevel.Information);
    })
    .Build();

await host.RunAsync();
EOF
```

Créez le Dockerfile:

```bash
cat > Dockerfile << 'EOF'
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY StockNotificationService.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "StockNotificationService.dll"]
EOF
```

==> **Ce qu'on a appris:**
- BackgroundService = service qui tourne en arrière-plan
- EventingBasicConsumer = écouter messages
- QueueDeclare = créer queue si n'existe pas
- QueueBind = lier queue à exchange avec routing key
- BasicConsume = commencer à consommer
- autoAck: false = acknowledge manuel
- BasicAck = confirmer traitement réussi
- BasicNack = rejeter et remettre en queue
- BackgroundService parfait pour consumers

-------------------------------------

## 6) Ajouter le Consumer au docker-compose

Dans cette section, on ajoute le service de notification.

Modifiez docker-compose.yml:

```bash
cd ~/Projet_02

cat > docker-compose.yml << 'EOF'
version: '3.8'

services:
  api:
    build: ./services/inventory-api
    ports:
      - "3000:3000"
    environment:
      - NODE_ENV=development
      - DB_HOST=postgres
      - RABBITMQ_URL=amqp://admin:secret@rabbitmq:5672
    depends_on:
      - postgres
      - rabbitmq
    networks:
      - app-network

  product-api:
    build: ./services/product-api/ProductApi
    ports:
      - "5000:5000"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - RabbitMQ__Host=rabbitmq
      - RabbitMQ__Username=admin
      - RabbitMQ__Password=secret
    depends_on:
      - postgres
      - rabbitmq
    networks:
      - app-network

  stock-notification:
    build: ./services/stock-notification-service/StockNotificationService
    environment:
      - RABBITMQ_HOST=rabbitmq
      - RABBITMQ_PORT=5672
      - RABBITMQ_USER=admin
      - RABBITMQ_PASS=secret
    depends_on:
      - rabbitmq
    networks:
      - app-network
    restart: unless-stopped

  rabbitmq:
    image: rabbitmq:3-management-alpine
    ports:
      - "5672:5672"
      - "15672:15672"
    environment:
      - RABBITMQ_DEFAULT_USER=admin
      - RABBITMQ_DEFAULT_PASS=secret
    volumes:
      - rabbitmq_data:/var/lib/rabbitmq
    networks:
      - app-network
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "ping"]
      interval: 10s
      timeout: 5s
      retries: 5

  postgres:
    image: postgres:15-alpine
    environment:
      - POSTGRES_DB=stockdb
      - POSTGRES_USER=admin
      - POSTGRES_PASSWORD=secret123
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
      - ./database/init.sql:/docker-entrypoint-initdb.d/init.sql
    networks:
      - app-network

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    networks:
      - app-network

networks:
  app-network:
    driver: bridge

volumes:
  postgres_data:
  rabbitmq_data:
EOF
```

==> **Ce qu'on a appris:**
- restart: unless-stopped = redémarre automatiquement
- Consumers n'exposent pas de ports (pas d'API)
- depends_on = attendre RabbitMQ avant démarrer
- Plusieurs services peuvent consommer même queue

-------------------------------------

## 7) Tester le système complet

Dans cette section, on teste la communication asynchrone.

Démarrez tout:

```bash
cd ~/Projet_02
docker compose up -d --build
```

Attendez 20 secondes puis vérifiez les logs:

```bash
docker compose logs -f stock-notification
```

Dans un autre terminal, créez un produit:

```bash
curl -X POST http://localhost:5000/api/products \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Test Product",
    "sku": "TEST-MSG-001",
    "quantity": 5,
    "price": 99.99,
    "category": "Test"
  }'
```

Regardez les logs du consumer - vous devez voir:
- "New product created: Test Product"
- "Low stock alert!"

Modifiez le stock:

```bash
curl -X PUT http://localhost:5000/api/products/1 \
  -H "Content-Type: application/json" \
  -d '{
    "id": 1,
    "name": "Updated Product",
    "sku": "LAP-DEL-001",
    "quantity": 25,
    "price": 1199.99,
    "category": "Computers",
    "reorderLevel": 10,
    "isActive": true
  }'
```

Regardez les logs - vous devez voir:
- "Stock changed for Product 1: XX -> 25"

Vérifiez dans RabbitMQ Management:

```bash
echo "http://localhost:15672"
# Allez dans Queues -> stock.notifications
# Vous verrez les messages traités
```

==> **Ce qu'on a appris:**
- Producer (API) et Consumer (notification) sont découplés
- Messages transitent par RabbitMQ
- Consumer traite messages de manière asynchrone
- Scalable = plusieurs consumers peuvent traiter en parallèle
- Résilient = messages persistent même si consumer down

-------------------------------------

## 8) Créer différents types d'exchanges

Dans cette section, on expérimente avec les exchanges.

Créez test-exchanges.sh:

```bash
cd ~/Projet_02/scripts
cat > test-exchanges.sh << 'EOF'
#!/bin/bash

echo "=========================================="
echo "Testing RabbitMQ Exchanges"
echo "=========================================="

# Test Direct Exchange
echo -e "\n1. Creating Direct Exchange..."
docker compose exec rabbitmq rabbitmqadmin declare exchange \
  name=orders.direct type=direct durable=true

# Test Fanout Exchange
echo -e "\n2. Creating Fanout Exchange..."
docker compose exec rabbitmq rabbitmqadmin declare exchange \
  name=notifications.fanout type=fanout durable=true

# Test Topic Exchange
echo -e "\n3. Creating Topic Exchange..."
docker compose exec rabbitmq rabbitmqadmin declare exchange \
  name=logs.topic type=topic durable=true

# Create queues
echo -e "\n4. Creating test queues..."
docker compose exec rabbitmq rabbitmqadmin declare queue \
  name=test.queue1 durable=true

docker compose exec rabbitmq rabbitmqadmin declare queue \
  name=test.queue2 durable=true

# Bind queues
echo -e "\n5. Binding queues to exchanges..."
docker compose exec rabbitmq rabbitmqadmin declare binding \
  source=logs.topic destination=test.queue1 routing_key="error.*"

docker compose exec rabbitmq rabbitmqadmin declare binding \
  source=logs.topic destination=test.queue2 routing_key="*.critical"

echo -e "\n=========================================="
echo "Done! Check http://localhost:15672"
echo "=========================================="
EOF

chmod +x test-exchanges.sh
```

Exécutez:

```bash
cd ~/Projet_02
./scripts/test-exchanges.sh
```

==> **Ce qu'on a appris:**
- Direct = routage exact (routing_key = queue_name)
- Fanout = broadcast à toutes queues liées
- Topic = routage par pattern (*, #)
- * = exactement un mot
- # = zéro ou plusieurs mots
- Exemples: "error.*" matche "error.database", "error.api"
- "*.critical" matche "error.critical", "system.critical"

-------------------------------------

## 9) Implémenter Dead Letter Queue

Dans cette section, on gère les messages qui échouent.

Créez une queue DLQ:

```bash
cat > ~/Projet_02/scripts/setup-dlq.sh << 'EOF'
#!/bin/bash

echo "Setting up Dead Letter Queue..."

docker compose exec rabbitmq rabbitmqadmin declare exchange \
  name=dlx type=direct durable=true

docker compose exec rabbitmq rabbitmqadmin declare queue \
  name=stock.notifications.dlq durable=true

docker compose exec rabbitmq rabbitmqadmin declare binding \
  source=dlx destination=stock.notifications.dlq routing_key=stock.notifications

docker compose exec rabbitmq rabbitmqadmin declare queue \
  name=stock.notifications.v2 \
  durable=true \
  arguments='{"x-dead-letter-exchange":"dlx","x-dead-letter-routing-key":"stock.notifications"}'

echo "Dead Letter Queue configured!"
echo "Failed messages will go to: stock.notifications.dlq"
EOF

chmod +x ~/Projet_02/scripts/setup-dlq.sh
./scripts/setup-dlq.sh
```

==> **Ce qu'on a appris:**
- DLQ = Dead Letter Queue (queue des messages morts)
- x-dead-letter-exchange = exchange pour messages rejetés
- Messages vont en DLQ si:
  - Consumer rejette avec BasicNack
  - Message expire (TTL)
  - Queue pleine (max-length)
- Permet de debugger messages problématiques
- Évite perte de données

-------------------------------------

## 10) Monitoring avec RabbitMQ Management

Dans cette section, on utilise l'interface de gestion.

Ouvrez RabbitMQ Management:

```bash
echo "http://localhost:15672"
# Login: admin / secret
```

**Sections importantes:**

1. **Overview**
   - Vue globale du serveur
   - Taux de messages (publish/delivery)
   - Nombre de connexions

2. **Connections**
   - Voir tous les clients connectés
   - Product-api, stock-notification

3. **Channels**
   - Canaux actifs
   - Messages in/out

4. **Exchanges**
   - stock.events (Topic)
   - Voir bindings

5. **Queues**
   - stock.notifications
   - Messages prêts/non-ackés
   - Taux de consommation

6. **Admin > Policies**
   - Configurer HA (High Availability)
   - Message TTL
   - Max length

==> **Ce qu'on a appris:**
- Management UI = outil de monitoring essentiel
- Voir messages en temps réel
- Purger queues si nécessaire
- Republier messages depuis DLQ
- Diagnostiquer problèmes de performance

-------------------------------------

## Résumé des commandes essentielles

RabbitMQ CLI (rabbitmqadmin):
```bash
# Lister exchanges
docker compose exec rabbitmq rabbitmqadmin list exchanges

# Lister queues
docker compose exec rabbitmq rabbitmqadmin list queues

# Créer exchange
docker compose exec rabbitmq rabbitmqadmin declare exchange \
  name=my.exchange type=topic durable=true

# Créer queue
docker compose exec rabbitmq rabbitmqadmin declare queue \
  name=my.queue durable=true

# Lier queue à exchange
docker compose exec rabbitmq rabbitmqadmin declare binding \
  source=my.exchange destination=my.queue routing_key="my.key"

# Purger queue
docker compose exec rabbitmq rabbitmqadmin purge queue name=my.queue
```

Docker:
```bash
docker compose up -d rabbitmq                 # Démarrer
docker compose logs -f stock-notification     # Voir logs consumer
docker compose restart stock-notification     # Redémarrer consumer
```

-------------------------------------

## Conclusion

Vous maîtrisez maintenant:
- ✅ Concepts RabbitMQ (exchanges, queues, bindings)
- ✅ Publisher dans API .NET
- ✅ Consumer avec BackgroundService
- ✅ Communication asynchrone entre microservices
- ✅ Types d'exchanges (Direct, Fanout, Topic)
- ✅ Dead Letter Queues
- ✅ Monitoring avec Management UI
- ✅ Architecture event-driven

**Prochaine étape:** TP05 - Redis & Caching où vous allez optimiser les performances avec du caching

**Votre projet maintenant:**
```
Projet_02/
├── docker-compose.yml
├── services/
│   ├── inventory-api/              (Node.js - TP01)
│   ├── product-api/                (.NET API - TP03)
│   │   └── ProductApi/
│   │       ├── Messaging/          (RabbitMQ Publisher)
│   │       └── ...
│   └── stock-notification-service/ (Consumer - TP04)
│       └── StockNotificationService/
│           ├── StockEventConsumer.cs
│           └── ...
├── database/
│   └── init.sql
└── scripts/
    ├── backup.sh
    ├── test-api.sh
    ├── test-exchanges.sh
    └── setup-dlq.sh
```
