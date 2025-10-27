# TP05 : Redis - Caching & Performance
-------------------------------------

**Objectif:** Optimiser les performances avec Redis

**Durée:** 1 jour (7 heures)

**Ce que vous allez construire:** Un système de cache distribué pour accélérer l'API

**Prérequis:** TP01, TP02, TP03 complétés

-------------------------------------

## 1) Comprendre Redis

Dans cette section, on découvre Redis et le caching.

**Qu'est-ce que Redis?**
- Base de données en mémoire (RAM)
- Très rapide (< 1ms pour lire/écrire)
- Structures de données: String, Hash, List, Set, Sorted Set
- Utilisé pour: cache, sessions, queues, pub/sub

**Pourquoi cacher?**
- Réduire charge sur la base de données
- Réponses plus rapides (ms vs secondes)
- Meilleure scalabilité
- Moins de coûts d'infrastructure

**Stratégies de cache:**
- **Cache-Aside**: App gère le cache
- **Write-Through**: Écrire DB + cache ensemble
- **Write-Behind**: Écrire cache puis DB async
- **Refresh-Ahead**: Rafraîchir avant expiration

==> **Ce qu'on a appris:**
- Redis = cache distribué in-memory
- Cache = copie temporaire des données
- TTL (Time To Live) = durée de vie du cache
- Invalidation = supprimer cache obsolète

-------------------------------------

## 2) Vérifier Redis dans docker-compose

Dans cette section, on s'assure que Redis tourne.

Vérifiez le docker-compose.yml:

```bash
cd ~/Projet_02
docker compose ps redis
```

Si Redis n'est pas démarré:

```bash
docker compose up -d redis
```

Testez la connexion:

```bash
docker compose exec redis redis-cli ping
# Devrait répondre: PONG
```

Commandes Redis de base:

```bash
docker compose exec redis redis-cli

# Dans redis-cli:
SET test "Hello Redis"
GET test
KEYS *
DEL test
QUIT
```

==> **Ce qu'on a appris:**
- redis-cli = client ligne de commande
- SET key value = écrire
- GET key = lire
- KEYS * = lister toutes les clés (éviter en prod!)
- DEL key = supprimer
- Port 6379 = port par défaut Redis

-------------------------------------

## 3) Ajouter Redis à l'API .NET

Dans cette section, on intègre Redis dans l'API.

Installez le package:

```bash
cd ~/Projet_02/services/product-api/ProductApi
dotnet add package StackExchange.Redis --version 2.7.10
```

Créez le dossier Services:

```bash
mkdir Services
```

Créez ICacheService.cs:

```bash
cat > Services/ICacheService.cs << 'EOF'
namespace ProductApi.Services;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);
    Task RemoveAsync(string key);
    Task RemoveByPrefixAsync(string prefix);
}
EOF
```

Créez RedisCacheService.cs:

```bash
cat > Services/RedisCacheService.cs << 'EOF'
using System.Text.Json;
using StackExchange.Redis;

namespace ProductApi.Services;

public class RedisCacheService : ICacheService
{
    private readonly IDatabase _database;
    private readonly IServer _server;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(IConnectionMultiplexer redis, ILogger<RedisCacheService> logger)
    {
        _database = redis.GetDatabase();
        _server = redis.GetServer(redis.GetEndPoints().First());
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        try
        {
            var value = await _database.StringGetAsync(key);
            if (value.IsNullOrEmpty)
            {
                _logger.LogDebug("Cache miss for key: {Key}", key);
                return default;
            }

            _logger.LogDebug("Cache hit for key: {Key}", key);
            return JsonSerializer.Deserialize<T>(value!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting cache for key: {Key}", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
    {
        try
        {
            var json = JsonSerializer.Serialize(value);
            await _database.StringSetAsync(key, json, expiration);
            _logger.LogDebug("Cache set for key: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting cache for key: {Key}", key);
        }
    }

    public async Task RemoveAsync(string key)
    {
        try
        {
            await _database.KeyDeleteAsync(key);
            _logger.LogDebug("Cache removed for key: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing cache for key: {Key}", key);
        }
    }

    public async Task RemoveByPrefixAsync(string prefix)
    {
        try
        {
            var keys = _server.Keys(pattern: $"{prefix}*").ToArray();
            if (keys.Length > 0)
            {
                await _database.KeyDeleteAsync(keys);
                _logger.LogDebug("Cache removed for prefix: {Prefix} ({Count} keys)", prefix, keys.Length);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing cache by prefix: {Prefix}", prefix);
        }
    }
}
EOF
```

Modifiez appsettings.json:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > appsettings.json << 'EOF'
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "DefaultConnection": "Host=postgres;Port=5432;Database=stockdb;Username=admin;Password=secret123"
  },
  "Redis": {
    "ConnectionString": "redis:6379",
    "InstanceName": "ProductApi:"
  }
}
EOF
```

Modifiez Program.cs:

```bash
cat > Program.cs << 'EOF'
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using ProductApi.Data;
using ProductApi.Messaging;
using ProductApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// Configure Redis
var redisConnection = builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(redisConnection));
builder.Services.AddScoped<ICacheService, RedisCacheService>();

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
- StackExchange.Redis = client officiel .NET
- IConnectionMultiplexer = connexion Redis (Singleton)
- IDatabase = interface pour opérations Redis
- StringGetAsync/StringSetAsync = get/set en Redis
- JsonSerializer = sérialiser objets C# en JSON
- Gestion d'erreurs = continuer si Redis down

-------------------------------------

## 4) Implémenter le cache dans le Controller

Dans cette section, on utilise Redis pour cacher les produits.

Modifiez ProductsController.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Controllers/ProductsController.cs << 'EOF'
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductApi.Data;
using ProductApi.Models;
using ProductApi.Messaging;
using ProductApi.Services;

namespace ProductApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IMessagePublisher _publisher;
    private readonly ICacheService _cache;
    private readonly ILogger<ProductsController> _logger;
    private const string CACHE_KEY_PREFIX = "product:";
    private const string CACHE_LIST_KEY = "products:list";

    public ProductsController(
        AppDbContext context,
        IMessagePublisher publisher,
        ICacheService cache,
        ILogger<ProductsController> logger)
    {
        _context = context;
        _publisher = publisher;
        _cache = cache;
        _logger = logger;
    }

    // GET: api/products
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Product>>> GetProducts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var cacheKey = $"{CACHE_LIST_KEY}:page{page}:size{pageSize}";

        // Try get from cache
        var cachedProducts = await _cache.GetAsync<List<Product>>(cacheKey);
        if (cachedProducts != null)
        {
            _logger.LogInformation("Returning {Count} products from cache", cachedProducts.Count);
            return Ok(cachedProducts);
        }

        // Get from database
        var products = await _context.Products
            .Include(p => p.Supplier)
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Store in cache for 5 minutes
        await _cache.SetAsync(cacheKey, products, TimeSpan.FromMinutes(5));

        _logger.LogInformation("Returning {Count} products from database", products.Count);
        return Ok(products);
    }

    // GET: api/products/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Product>> GetProduct(int id)
    {
        var cacheKey = $"{CACHE_KEY_PREFIX}{id}";

        // Try get from cache
        var cachedProduct = await _cache.GetAsync<Product>(cacheKey);
        if (cachedProduct != null)
        {
            _logger.LogInformation("Returning product {Id} from cache", id);
            return Ok(cachedProduct);
        }

        // Get from database
        var product = await _context.Products
            .Include(p => p.Supplier)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        // Store in cache for 10 minutes
        await _cache.SetAsync(cacheKey, product, TimeSpan.FromMinutes(10));

        _logger.LogInformation("Returning product {Id} from database", id);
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

        // Invalidate list cache
        await _cache.RemoveByPrefixAsync(CACHE_LIST_KEY);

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

        // Invalidate cache
        await _cache.RemoveAsync($"{CACHE_KEY_PREFIX}{id}");
        await _cache.RemoveByPrefixAsync(CACHE_LIST_KEY);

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

        // Invalidate cache
        await _cache.RemoveAsync($"{CACHE_KEY_PREFIX}{id}");
        await _cache.RemoveByPrefixAsync(CACHE_LIST_KEY);

        // Publish event
        _publisher.PublishProductDeleted(product.Id, productName);

        return NoContent();
    }
}
EOF
```

==> **Ce qu'on a appris:**
- Cache-Aside pattern = App gère le cache
- Essayer cache d'abord, sinon DB
- Invalider cache après UPDATE/DELETE/CREATE
- TTL différents selon l'usage (5min list, 10min single)
- RemoveByPrefix = invalider toutes les pages
- Toujours logger cache hits/misses

-------------------------------------

## 5) Tester les performances

Dans cette section, on compare les temps avec/sans cache.

Reconstruisez et démarrez:

```bash
cd ~/Projet_02
docker compose up -d --build product-api
```

Créez test-cache.sh:

```bash
cat > scripts/test-cache.sh << 'EOF'
#!/bin/bash

API_URL="http://localhost:5000/api/products"

echo "=========================================="
echo "Testing Cache Performance"
echo "=========================================="

echo -e "\n1. First request (cold cache):"
time curl -s "$API_URL/1" > /dev/null

echo -e "\n2. Second request (hot cache):"
time curl -s "$API_URL/1" > /dev/null

echo -e "\n3. Third request (hot cache):"
time curl -s "$API_URL/1" > /dev/null

echo -e "\n=========================================="

echo -e "\n4. List - First request (cold cache):"
time curl -s "$API_URL?page=1&pageSize=10" > /dev/null

echo -e "\n5. List - Second request (hot cache):"
time curl -s "$API_URL?page=1&pageSize=10" > /dev/null

echo -e "\n=========================================="
echo "Check logs: docker compose logs product-api"
echo "=========================================="
EOF

chmod +x scripts/test-cache.sh
```

Exécutez:

```bash
./scripts/test-cache.sh
```

Vérifiez les logs:

```bash
docker compose logs product-api | grep -i cache
```

Vous devriez voir:
- Premier appel: "from database"
- Deuxième appel: "from cache"

Vérifiez dans Redis:

```bash
docker compose exec redis redis-cli
KEYS ProductApi:*
GET "ProductApi:product:1"
TTL "ProductApi:product:1"
QUIT
```

==> **Ce qu'on a appris:**
- Cache hit = beaucoup plus rapide
- TTL = voir temps restant avant expiration
- KEYS en dev seulement (lent en prod)
- Logs = essentiels pour debugger cache

-------------------------------------

## 6) Implémenter différentes structures Redis

Dans cette section, on utilise Hash, List, Set.

Créez RedisExamplesController.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Controllers/RedisExamplesController.cs << 'EOF'
using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;

namespace ProductApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RedisExamplesController : ControllerBase
{
    private readonly IDatabase _redis;
    private readonly ILogger<RedisExamplesController> _logger;

    public RedisExamplesController(IConnectionMultiplexer redis, ILogger<RedisExamplesController> logger)
    {
        _redis = redis.GetDatabase();
        _logger = logger;
    }

    // String operations
    [HttpGet("string/set")]
    public async Task<IActionResult> SetString([FromQuery] string key, [FromQuery] string value)
    {
        await _redis.StringSetAsync(key, value, TimeSpan.FromMinutes(5));
        return Ok(new { message = $"Set {key} = {value}" });
    }

    [HttpGet("string/get")]
    public async Task<IActionResult> GetString([FromQuery] string key)
    {
        var value = await _redis.StringGetAsync(key);
        return Ok(new { key, value = value.ToString() });
    }

    // Hash operations (like object with fields)
    [HttpPost("hash/user")]
    public async Task<IActionResult> SetUserHash([FromBody] UserHash user)
    {
        var key = $"user:{user.Id}";
        await _redis.HashSetAsync(key, new HashEntry[] {
            new("name", user.Name),
            new("email", user.Email),
            new("age", user.Age)
        });
        await _redis.KeyExpireAsync(key, TimeSpan.FromHours(1));
        return Ok(new { message = $"User {user.Id} saved" });
    }

    [HttpGet("hash/user/{id}")]
    public async Task<IActionResult> GetUserHash(int id)
    {
        var key = $"user:{id}";
        var hash = await _redis.HashGetAllAsync(key);
        if (hash.Length == 0) return NotFound();

        var user = new
        {
            Id = id,
            Name = hash.First(h => h.Name == "name").Value.ToString(),
            Email = hash.First(h => h.Name == "email").Value.ToString(),
            Age = (int)hash.First(h => h.Name == "age").Value
        };
        return Ok(user);
    }

    // List operations (like queue)
    [HttpPost("list/push")]
    public async Task<IActionResult> PushToList([FromQuery] string list, [FromQuery] string value)
    {
        await _redis.ListRightPushAsync(list, value);
        var length = await _redis.ListLengthAsync(list);
        return Ok(new { message = $"Pushed {value} to {list}", length });
    }

    [HttpGet("list/pop")]
    public async Task<IActionResult> PopFromList([FromQuery] string list)
    {
        var value = await _redis.ListLeftPopAsync(list);
        return Ok(new { value = value.ToString() });
    }

    [HttpGet("list/all")]
    public async Task<IActionResult> GetList([FromQuery] string list)
    {
        var values = await _redis.ListRangeAsync(list);
        return Ok(values.Select(v => v.ToString()));
    }

    // Set operations (unique values)
    [HttpPost("set/add")]
    public async Task<IActionResult> AddToSet([FromQuery] string set, [FromQuery] string value)
    {
        var added = await _redis.SetAddAsync(set, value);
        return Ok(new { added, message = $"Added {value} to {set}" });
    }

    [HttpGet("set/members")]
    public async Task<IActionResult> GetSetMembers([FromQuery] string set)
    {
        var members = await _redis.SetMembersAsync(set);
        return Ok(members.Select(m => m.ToString()));
    }

    [HttpGet("set/contains")]
    public async Task<IActionResult> SetContains([FromQuery] string set, [FromQuery] string value)
    {
        var contains = await _redis.SetContainsAsync(set, value);
        return Ok(new { set, value, contains });
    }

    // Sorted Set (with scores)
    [HttpPost("zset/add")]
    public async Task<IActionResult> AddToSortedSet(
        [FromQuery] string set,
        [FromQuery] string member,
        [FromQuery] double score)
    {
        await _redis.SortedSetAddAsync(set, member, score);
        return Ok(new { message = $"Added {member} with score {score}" });
    }

    [HttpGet("zset/range")]
    public async Task<IActionResult> GetSortedSetRange([FromQuery] string set)
    {
        var members = await _redis.SortedSetRangeByScoreAsync(set);
        return Ok(members.Select(m => m.ToString()));
    }
}

public class UserHash
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int Age { get; set; }
}
EOF
```

Testez les structures:

```bash
# String
curl "http://localhost:5000/api/redisexamples/string/set?key=test&value=hello"
curl "http://localhost:5000/api/redisexamples/string/get?key=test"

# Hash
curl -X POST http://localhost:5000/api/redisexamples/hash/user \
  -H "Content-Type: application/json" \
  -d '{"id":1,"name":"John Doe","email":"john@test.com","age":30}'

curl http://localhost:5000/api/redisexamples/hash/user/1

# List
curl -X POST "http://localhost:5000/api/redisexamples/list/push?list=tasks&value=task1"
curl -X POST "http://localhost:5000/api/redisexamples/list/push?list=tasks&value=task2"
curl "http://localhost:5000/api/redisexamples/list/all?list=tasks"
curl "http://localhost:5000/api/redisexamples/list/pop?list=tasks"

# Set
curl -X POST "http://localhost:5000/api/redisexamples/set/add?set=tags&value=dotnet"
curl -X POST "http://localhost:5000/api/redisexamples/set/add?set=tags&value=redis"
curl "http://localhost:5000/api/redisexamples/set/members?set=tags"
curl "http://localhost:5000/api/redisexamples/set/contains?set=tags&value=dotnet"

# Sorted Set
curl -X POST "http://localhost:5000/api/redisexamples/zset/add?set=scores&member=alice&score=95"
curl -X POST "http://localhost:5000/api/redisexamples/zset/add?set=scores&member=bob&score=87"
curl "http://localhost:5000/api/redisexamples/zset/range?set=scores"
```

==> **Ce qu'on a appris:**
- **String** = valeur simple (cache, sessions)
- **Hash** = objet avec champs (user profile)
- **List** = liste ordonnée (queue, timeline)
- **Set** = valeurs uniques (tags, followers)
- **Sorted Set** = set avec score (leaderboard, priorités)
- Chaque structure pour un usage spécifique

-------------------------------------

## 7) Implémenter un cache de sessions

Dans cette section, on utilise Redis pour les sessions utilisateur.

Créez SessionService.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Services/SessionService.cs << 'EOF'
using StackExchange.Redis;
using System.Text.Json;

namespace ProductApi.Services;

public class SessionService
{
    private readonly IDatabase _redis;
    private readonly ILogger<SessionService> _logger;
    private const string SESSION_PREFIX = "session:";
    private readonly TimeSpan _sessionDuration = TimeSpan.FromHours(24);

    public SessionService(IConnectionMultiplexer redis, ILogger<SessionService> logger)
    {
        _redis = redis.GetDatabase();
        _logger = logger;
    }

    public async Task<string> CreateSessionAsync(int userId, string username)
    {
        var sessionId = Guid.NewGuid().ToString();
        var sessionData = new
        {
            UserId = userId,
            Username = username,
            CreatedAt = DateTime.UtcNow,
            LastActivity = DateTime.UtcNow
        };

        var key = $"{SESSION_PREFIX}{sessionId}";
        var json = JsonSerializer.Serialize(sessionData);
        await _redis.StringSetAsync(key, json, _sessionDuration);

        _logger.LogInformation("Session created for user {Username}: {SessionId}", username, sessionId);
        return sessionId;
    }

    public async Task<T?> GetSessionAsync<T>(string sessionId)
    {
        var key = $"{SESSION_PREFIX}{sessionId}";
        var json = await _redis.StringGetAsync(key);

        if (json.IsNullOrEmpty)
        {
            _logger.LogWarning("Session not found: {SessionId}", sessionId);
            return default;
        }

        // Refresh expiration
        await _redis.KeyExpireAsync(key, _sessionDuration);

        return JsonSerializer.Deserialize<T>(json!);
    }

    public async Task DeleteSessionAsync(string sessionId)
    {
        var key = $"{SESSION_PREFIX}{sessionId}";
        await _redis.KeyDeleteAsync(key);
        _logger.LogInformation("Session deleted: {SessionId}", sessionId);
    }

    public async Task<bool> ValidateSessionAsync(string sessionId)
    {
        var key = $"{SESSION_PREFIX}{sessionId}";
        return await _redis.KeyExistsAsync(key);
    }
}
EOF
```

==> **Ce qu'on a appris:**
- Sessions = garder utilisateur connecté
- SessionId = UUID unique
- TTL = durée de vie session (24h)
- KeyExpire = renouveler session à chaque activité
- Redis idéal pour sessions (rapide + distribué)

-------------------------------------

## 8) Monitoring Redis

Dans cette section, on surveille les performances Redis.

Commandes de monitoring:

```bash
# Infos générales
docker compose exec redis redis-cli INFO

# Statistiques mémoire
docker compose exec redis redis-cli INFO memory

# Statistiques CPU
docker compose exec redis redis-cli INFO cpu

# Stats clients connectés
docker compose exec redis redis-cli INFO clients

# Stats commandes exécutées
docker compose exec redis redis-cli INFO stats

# Monitor en temps réel
docker compose exec redis redis-cli MONITOR
# (Ctrl+C pour arrêter)

# Voir toutes les clés avec pattern
docker compose exec redis redis-cli --scan --pattern "ProductApi:*"

# Taille d'une clé
docker compose exec redis redis-cli MEMORY USAGE "ProductApi:product:1"

# Voir utilisation mémoire totale
docker compose exec redis redis-cli INFO memory | grep used_memory_human
```

Créez monitor-redis.sh:

```bash
cd ~/Projet_02/scripts
cat > monitor-redis.sh << 'EOF'
#!/bin/bash

echo "=========================================="
echo "Redis Monitoring"
echo "=========================================="

echo -e "\n📊 Memory Usage:"
docker compose exec redis redis-cli INFO memory | grep "used_memory_human\|used_memory_peak_human\|maxmemory_human"

echo -e "\n👥 Connected Clients:"
docker compose exec redis redis-cli INFO clients | grep "connected_clients"

echo -e "\n🔑 Total Keys:"
docker compose exec redis redis-cli DBSIZE

echo -e "\n⚡ Commands/sec:"
docker compose exec redis redis-cli INFO stats | grep "instantaneous_ops_per_sec"

echo -e "\n🔍 Sample Keys:"
docker compose exec redis redis-cli --scan --pattern "*" | head -10

echo -e "\n=========================================="
EOF

chmod +x monitor-redis.sh
```

Exécutez:

```bash
./scripts/monitor-redis.sh
```

==> **Ce qu'on a appris:**
- INFO = statistiques détaillées
- MONITOR = voir toutes les commandes en temps réel (éviter en prod)
- MEMORY USAGE = taille d'une clé
- DBSIZE = nombre total de clés
- --scan = itérer sans bloquer le serveur
- used_memory = mémoire utilisée
- maxmemory = limite mémoire configurée

-------------------------------------

## 9) Gérer l'expiration et la persistance

Dans cette section, on configure Redis pour la production.

Créez redis.conf:

```bash
cd ~/Projet_02
mkdir -p config
cat > config/redis.conf << 'EOF'
# Max memory (256MB)
maxmemory 256mb

# Eviction policy when max memory reached
maxmemory-policy allkeys-lru

# Save snapshots
save 900 1      # After 900 sec (15 min) if at least 1 key changed
save 300 10     # After 300 sec (5 min) if at least 10 keys changed
save 60 10000   # After 60 sec if at least 10000 keys changed

# RDB file name
dbfilename dump.rdb

# Directory for RDB file
dir /data

# AOF (Append Only File) - log all writes
appendonly yes
appendfilename "appendonly.aof"

# AOF sync strategy
appendfsync everysec

# Logging
loglevel notice
EOF
```

Modifiez docker-compose.yml pour utiliser la config:

```bash
cd ~/Projet_02

# Modifier uniquement la section redis
cat >> docker-compose.yml << 'EOF'

# Dans la section redis:
#   volumes:
#     - rabbitmq_data:/var/lib/rabbitmq
#     - ./config/redis.conf:/usr/local/etc/redis/redis.conf
#   command: redis-server /usr/local/etc/redis/redis.conf
EOF

echo "Modifiez manuellement docker-compose.yml pour ajouter la config Redis"
```

==> **Ce qu'on a appris:**
- maxmemory = limite mémoire Redis
- allkeys-lru = supprimer clés les moins récemment utilisées
- RDB = snapshot à intervalles réguliers
- AOF = log de toutes les écritures
- appendfsync everysec = sync AOF chaque seconde
- Compromis: performance vs durabilité
- RDB + AOF = meilleure sécurité données

-------------------------------------

## 10) Patterns avancés de caching

Dans cette section, on implémente des patterns avancés.

Créez CacheHelper.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi/Services

cat > CacheHelper.cs << 'EOF'
namespace ProductApi.Services;

public static class CacheHelper
{
    // Cache-Aside pattern
    public static async Task<T> GetOrSetAsync<T>(
        this ICacheService cache,
        string key,
        Func<Task<T>> dataFactory,
        TimeSpan? expiration = null)
    {
        // Try get from cache
        var cachedValue = await cache.GetAsync<T>(key);
        if (cachedValue != null)
        {
            return cachedValue;
        }

        // Get from source
        var value = await dataFactory();

        // Store in cache
        if (value != null)
        {
            await cache.SetAsync(key, value, expiration);
        }

        return value;
    }

    // Refresh-Ahead pattern
    public static async Task<T> GetWithRefreshAsync<T>(
        this ICacheService cache,
        string key,
        Func<Task<T>> dataFactory,
        TimeSpan expiration,
        TimeSpan refreshThreshold)
    {
        var cachedValue = await cache.GetAsync<T>(key);

        if (cachedValue != null)
        {
            // Check if we should refresh in background
            // (cette logique nécessiterait de stocker le timestamp)
            return cachedValue;
        }

        var value = await dataFactory();
        if (value != null)
        {
            await cache.SetAsync(key, value, expiration);
        }

        return value;
    }
}
EOF
```

Exemple d'utilisation dans ProductsController:

```csharp
// Au lieu de:
var cachedProduct = await _cache.GetAsync<Product>(cacheKey);
if (cachedProduct != null) return Ok(cachedProduct);
var product = await _context.Products.FindAsync(id);
await _cache.SetAsync(cacheKey, product, TimeSpan.FromMinutes(10));

// Utilisez:
var product = await _cache.GetOrSetAsync(
    cacheKey,
    async () => await _context.Products.FindAsync(id),
    TimeSpan.FromMinutes(10)
);
```

==> **Ce qu'on a appris:**
- GetOrSet = pattern commun simplifié
- Extension methods = ajouter méthodes à interfaces
- Func<Task<T>> = fonction asynchrone qui retourne T
- Refresh-Ahead = rafraîchir avant expiration
- Cache warming = pré-charger données importantes

-------------------------------------

## Résumé des commandes essentielles

Redis CLI:
```bash
# Connexion
docker compose exec redis redis-cli

# Strings
SET key value EX 60          # Set avec expiration 60sec
GET key
DEL key
EXISTS key
TTL key                      # Temps restant avant expiration

# Hash
HSET user:1 name "John"
HGET user:1 name
HGETALL user:1
HDEL user:1 name

# List
LPUSH mylist "value"         # Push à gauche
RPUSH mylist "value"         # Push à droite
LPOP mylist                  # Pop de gauche
LRANGE mylist 0 -1          # Tous les éléments

# Set
SADD myset "value"
SMEMBERS myset
SISMEMBER myset "value"

# Sorted Set
ZADD scores 100 "alice"
ZRANGE scores 0 -1 WITHSCORES

# Monitoring
INFO memory
DBSIZE
KEYS pattern
MONITOR
```

-------------------------------------

## Conclusion

Vous maîtrisez maintenant:
- ✅ Redis comme cache distribué
- ✅ Intégration Redis dans API .NET
- ✅ Cache-Aside pattern
- ✅ Invalidation de cache
- ✅ Structures Redis (String, Hash, List, Set, Sorted Set)
- ✅ Sessions utilisateur
- ✅ Monitoring et performances
- ✅ Configuration pour production
- ✅ Patterns avancés de caching

**Prochaine étape:** TP06 - Data Import/Export avec CSV où vous allez importer et exporter des données

**Votre projet maintenant:**
```
Projet_02/
├── docker-compose.yml
├── config/
│   └── redis.conf
├── services/
│   ├── inventory-api/
│   ├── product-api/
│   │   └── ProductApi/
│   │       ├── Services/
│   │       │   ├── ICacheService.cs
│   │       │   ├── RedisCacheService.cs
│   │       │   ├── SessionService.cs
│   │       │   └── CacheHelper.cs
│   │       └── ...
│   └── stock-notification-service/
└── scripts/
    ├── backup.sh
    ├── test-api.sh
    ├── test-cache.sh
    └── monitor-redis.sh
```
