using Microsoft.AspNetCore.Mvc;
using StockManagement.Services;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DataStreamingController : ControllerBase
{
    private readonly IDataImportService _dataImportService;
    private readonly IRabbitMQService _rabbitMQService;
    private readonly ILogger<DataStreamingController> _logger;

    public DataStreamingController(
        IDataImportService dataImportService,
        IRabbitMQService rabbitMQService,
        ILogger<DataStreamingController> logger)
    {
        _dataImportService = dataImportService;
        _rabbitMQService = rabbitMQService;
        _logger = logger;
    }

    /// <summary>
    /// Importer les fournisseurs à partir du fichier CSV
    /// </summary>
    [HttpPost("import/suppliers")]
    public async Task<ActionResult<ImportResult>> ImportSuppliers([FromQuery] string? filePath = null)
    {
        try
        {
            var csvPath = filePath ?? "/app/data/suppliers_test_data.csv";
            var result = await _dataImportService.ImportSuppliersFromCsvAsync(csvPath);

            if (result.IsSuccess)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing suppliers");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Importer les produits à partir du fichier CSV
    /// </summary>
    [HttpPost("import/products")]
    public async Task<ActionResult<ImportResult>> ImportProducts([FromQuery] string? filePath = null)
    {
        try
        {
            var csvPath = filePath ?? "/app/data/products_test_data.csv";
            var result = await _dataImportService.ImportProductsFromCsvAsync(csvPath);

            if (result.IsSuccess)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing products");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Importer les utilisateurs à partir du fichier CSV
    /// </summary>
    [HttpPost("import/users")]
    public async Task<ActionResult<ImportResult>> ImportUsers([FromQuery] string? filePath = null)
    {
        try
        {
            var csvPath = filePath ?? "/app/data/users_test_data.csv";
            var result = await _dataImportService.ImportUsersFromCsvAsync(csvPath);

            if (result.IsSuccess)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing users");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Importer toutes les données de test
    /// </summary>
    [HttpPost("import/all")]
    public async Task<ActionResult> ImportAllData()
    {
        try
        {
            var results = new Dictionary<string, ImportResult>();

            // Importer dans l'ordre: suppliers -> products -> users
            _logger.LogInformation("Starting complete data import...");

            // 1. Fournisseurs
            var suppliersResult = await _dataImportService.ImportSuppliersFromCsvAsync("/app/data/suppliers_test_data.csv");
            results["suppliers"] = suppliersResult;
            _logger.LogInformation("Suppliers import: {Success} success, {Failure} failures",
                suppliersResult.SuccessCount, suppliersResult.FailureCount);

            // 2. Produits (dépendent des fournisseurs)
            var productsResult = await _dataImportService.ImportProductsFromCsvAsync("/app/data/products_test_data.csv");
            results["products"] = productsResult;
            _logger.LogInformation("Products import: {Success} success, {Failure} failures",
                productsResult.SuccessCount, productsResult.FailureCount);

            // 3. Utilisateurs
            var usersResult = await _dataImportService.ImportUsersFromCsvAsync("/app/data/users_test_data.csv");
            results["users"] = usersResult;
            _logger.LogInformation("Users import: {Success} success, {Failure} failures",
                usersResult.SuccessCount, usersResult.FailureCount);

            // Publier événement de fin d'importation
            await _rabbitMQService.PublishEventAsync("data.import_completed", new
            {
                SuppliersCount = suppliersResult.SuccessCount,
                ProductsCount = productsResult.SuccessCount,
                UsersCount = usersResult.SuccessCount,
                TotalErrors = suppliersResult.FailureCount + productsResult.FailureCount + usersResult.FailureCount,
                CompletedAt = DateTime.UtcNow
            }, "System");

            return Ok(new
            {
                message = "Data import completed",
                results = results,
                summary = new
                {
                    totalSuccess = results.Values.Sum(r => r.SuccessCount),
                    totalFailures = results.Values.Sum(r => r.FailureCount),
                    hasErrors = results.Values.Any(r => !r.IsSuccess)
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during complete data import");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Démarrer le streaming de mises à jour en temps réel
    /// </summary>
    [HttpPost("stream/updates")]
    public async Task<ActionResult<ImportResult>> StreamUpdates([FromQuery] int batchSize = 10)
    {
        try
        {
            var result = await _dataImportService.StreamDataUpdatesAsync(batchSize);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error streaming updates");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Simuler des mises à jour temps réel pendant X minutes
    /// </summary>
    [HttpPost("stream/simulate")]
    public async Task<ActionResult<ImportResult>> SimulateRealtimeUpdates([FromQuery] int durationMinutes = 5)
    {
        try
        {
            // Démarrer la simulation en arrière-plan
            _ = Task.Run(async () =>
            {
                try
                {
                    await _dataImportService.SimulateRealtimeUpdatesAsync(durationMinutes);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in background simulation");
                }
            });

            return Ok(new
            {
                message = $"Realtime simulation started for {durationMinutes} minutes",
                duration = durationMinutes,
                startedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error starting realtime simulation");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Publier un événement personnalisé pour tester RabbitMQ
    /// </summary>
    [HttpPost("test/publish")]
    public async Task<ActionResult> PublishTestEvent([FromBody] TestEventRequest request)
    {
        try
        {
            await _rabbitMQService.PublishEventAsync(
                request.EventType,
                request.Data,
                request.EntityType,
                request.EntityId
            );

            return Ok(new
            {
                message = "Test event published successfully",
                eventType = request.EventType,
                entityType = request.EntityType,
                entityId = request.EntityId,
                publishedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing test event");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Obtenir le statut du système de streaming
    /// </summary>
    [HttpGet("status")]
    public ActionResult GetStreamingStatus()
    {
        try
        {
            return Ok(new
            {
                status = "running",
                rabbitMQConnected = true, // Vous pourriez vérifier la connexion réelle
                currentTime = DateTime.UtcNow,
                availableEndpoints = new[]
                {
                    "POST /api/datastreaming/import/suppliers",
                    "POST /api/datastreaming/import/products",
                    "POST /api/datastreaming/import/users",
                    "POST /api/datastreaming/import/all",
                    "POST /api/datastreaming/stream/updates",
                    "POST /api/datastreaming/stream/simulate",
                    "POST /api/datastreaming/test/publish"
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting streaming status");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Vérifier la santé de RabbitMQ
    /// </summary>
    [HttpGet("health")]
    public async Task<ActionResult> CheckHealth()
    {
        try
        {
            // Tenter de publier un événement de test
            await _rabbitMQService.PublishEventAsync("health.check", new
            {
                CheckedAt = DateTime.UtcNow,
                Source = "API"
            }, "System");

            return Ok(new
            {
                status = "healthy",
                rabbitMQ = "connected",
                checkedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "RabbitMQ health check failed");
            return StatusCode(503, new
            {
                status = "unhealthy",
                rabbitMQ = "disconnected",
                error = ex.Message,
                checkedAt = DateTime.UtcNow
            });
        }
    }
}

public class TestEventRequest
{
    public string EventType { get; set; } = string.Empty;
    public object Data { get; set; } = new();
    public string EntityType { get; set; } = string.Empty;
    public int? EntityId { get; set; }
}