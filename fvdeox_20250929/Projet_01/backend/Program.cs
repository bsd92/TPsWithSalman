using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using StockManagement.API.Data;
using StockManagement.API.Services;
using StockManagement.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers()
    .AddNewtonsoftJson(options =>
    {
        options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database
builder.Services.AddDbContext<StockContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(provider =>
{
    var connectionString = builder.Configuration["Redis__ConnectionString"] ?? "redis:6379";
    try
    {
        return ConnectionMultiplexer.Connect(connectionString);
    }
    catch
    {
        // Pour les tests, retourner null et utiliser NoopCache
        return null;
    }
});

builder.Services.AddScoped<ICacheService>(provider =>
{
    var redis = provider.GetService<IConnectionMultiplexer>();
    if (redis != null)
        return new CacheService(redis);
    else
        return new NoopCacheService();
});

builder.Services.AddScoped<IMessageService>(provider =>
{
    try
    {
        return new MessageService(provider.GetRequiredService<IConfiguration>());
    }
    catch
    {
        return new NoopMessageService();
    }
});

// Mapping service
builder.Services.AddScoped<IMappingService, MappingService>();

// RabbitMQ Services
builder.Services.AddSingleton<IRabbitMQService>(provider =>
{
    try
    {
        var logger = provider.GetRequiredService<ILogger<RabbitMQService>>();
        var configuration = provider.GetRequiredService<IConfiguration>();
        return new RabbitMQService(logger, configuration);
    }
    catch (Exception ex)
    {
        var logger = provider.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex, "Failed to initialize RabbitMQ service, RabbitMQ features will be disabled");
        // Return a no-op implementation for development/testing
        return new NoopRabbitMQService();
    }
});

builder.Services.AddScoped<IEventProcessingService, EventProcessingService>();
builder.Services.AddScoped<IDataImportService, DataImportService>();
builder.Services.AddHostedService<RabbitMQBackgroundService>();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

// Ensure database is created with retry logic
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<StockContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    int retryCount = 0;
    int maxRetries = 30; // 30 secondes max

    while (retryCount < maxRetries)
    {
        try
        {
            logger.LogInformation("Attempting to connect to database...");
            context.Database.EnsureCreated();
            logger.LogInformation("Database connection successful!");
            break;
        }
        catch (Exception ex)
        {
            retryCount++;
            logger.LogWarning($"Database connection failed (attempt {retryCount}/{maxRetries}): {ex.Message}");

            if (retryCount >= maxRetries)
            {
                logger.LogError("Failed to connect to database after maximum retries.");
                throw;
            }

            Thread.Sleep(1000); // Wait 1 second
        }
    }
}

app.Run("http://0.0.0.0:5000");