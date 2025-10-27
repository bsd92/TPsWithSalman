using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using StockManagement.API.Data;
using StockManagement.API.Models;
using StockManagement.API.DTOs;
using StockManagement.API.Services;

namespace StockManagement.Services
{
    public interface IDataImportService
    {
        Task<ImportResult> ImportSuppliersFromCsvAsync(string csvFilePath);
        Task<ImportResult> ImportProductsFromCsvAsync(string csvFilePath);
        Task<ImportResult> ImportUsersFromCsvAsync(string csvFilePath);
        Task<ImportResult> ImportOrdersFromCsvAsync(string csvFilePath);
        Task<ImportResult> StreamDataUpdatesAsync(int batchSize = 10);
        Task<ImportResult> SimulateRealtimeUpdatesAsync(int durationMinutes = 5);
    }

    public class DataImportService : IDataImportService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IRabbitMQService _rabbitMQService;
        private readonly ILogger<DataImportService> _logger;

        public DataImportService(
            IServiceScopeFactory scopeFactory,
            IRabbitMQService rabbitMQService,
            ILogger<DataImportService> logger)
        {
            _scopeFactory = scopeFactory;
            _rabbitMQService = rabbitMQService;
            _logger = logger;
        }

        // Helper method pour parser CSV correctement avec guillemets
        private static string[] ParseCsvLine(string line)
        {
            var results = new List<string>();
            var regex = new Regex(@",(?=(?:[^""]*""[^""]*"")*[^""]*$)");
            var fields = regex.Split(line);

            foreach (var field in fields)
            {
                results.Add(field.Trim().Trim('"'));
            }

            return results.ToArray();
        }

        public async Task<ImportResult> ImportSuppliersFromCsvAsync(string csvFilePath)
        {
            var result = new ImportResult { EntityType = "Supplier" };

            try
            {
                if (!File.Exists(csvFilePath))
                {
                    result.ErrorMessage = $"File not found: {csvFilePath}";
                    return result;
                }

                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<StockContext>();

                var lines = await File.ReadAllLinesAsync(csvFilePath);

                for (int i = 1; i < lines.Length; i++)
                {
                    try
                    {
                        var values = ParseCsvLine(lines[i]);

                        var supplier = new Supplier
                        {
                            Name = values[1],
                            ContactEmail = values[4],
                            ContactPhone = values[5],
                            Address = values[6],
                            IsActive = bool.Parse(values[7])
                        };

                        context.Suppliers.Add(supplier);
                        await context.SaveChangesAsync();

                        // Publier événement RabbitMQ
                        await _rabbitMQService.PublishEventAsync("supplier.created", new
                        {
                            SupplierId = supplier.Id,
                            Name = supplier.Name,
                            Email = supplier.ContactEmail,
                            IsActive = supplier.IsActive
                        }, "Supplier", supplier.Id);

                        result.SuccessCount++;

                        // Délai pour simuler le streaming temps réel
                        await Task.Delay(100);
                    }
                    catch (Exception ex)
                    {
                        result.FailureCount++;
                        result.Errors.Add($"Line {i}: {ex.Message}");
                        _logger.LogWarning(ex, "Failed to import supplier at line {Line}", i);
                    }
                }
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                _logger.LogError(ex, "Failed to import suppliers from {FilePath}", csvFilePath);
            }

            return result;
        }

        public async Task<ImportResult> ImportProductsFromCsvAsync(string csvFilePath)
        {
            var result = new ImportResult { EntityType = "Product" };

            try
            {
                if (!File.Exists(csvFilePath))
                {
                    result.ErrorMessage = $"File not found: {csvFilePath}";
                    return result;
                }

                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<StockContext>();

                var lines = await File.ReadAllLinesAsync(csvFilePath);

                for (int i = 1; i < lines.Length; i++)
                {
                    try
                    {
                        var values = ParseCsvLine(lines[i]);

                        var product = new Product
                        {
                            Name = values[1],
                            SKU = values[2],
                            Description = values[3],
                            Price = decimal.Parse(values[4]),
                            StockQuantity = int.Parse(values[5]),
                            MinimumStock = int.Parse(values[6]),
                            Category = values[7],
                            SupplierId = int.TryParse(values[8], out var supplierId) ? supplierId : null,
                            IsActive = bool.Parse(values[9])
                        };

                        context.Products.Add(product);
                        await context.SaveChangesAsync();

                        // Publier événement RabbitMQ
                        await _rabbitMQService.PublishEventAsync("product.created", new
                        {
                            ProductId = product.Id,
                            Name = product.Name,
                            SKU = product.SKU,
                            StockQuantity = product.StockQuantity,
                            Price = product.Price,
                            Category = product.Category
                        }, "Product", product.Id);

                        // Vérifier stock faible
                        if (product.StockQuantity <= product.MinimumStock)
                        {
                            await _rabbitMQService.PublishEventAsync("stock.low_threshold", new
                            {
                                ProductId = product.Id,
                                ProductName = product.Name,
                                CurrentStock = product.StockQuantity,
                                MinimumStock = product.MinimumStock,
                                Severity = product.StockQuantity == 0 ? "CRITICAL" : "WARNING"
                            }, "Product", product.Id);
                        }

                        result.SuccessCount++;

                        // Délai pour simuler le streaming
                        await Task.Delay(150);
                    }
                    catch (Exception ex)
                    {
                        result.FailureCount++;
                        result.Errors.Add($"Line {i}: {ex.Message}");
                        _logger.LogWarning(ex, "Failed to import product at line {Line}", i);
                    }
                }
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                _logger.LogError(ex, "Failed to import products from {FilePath}", csvFilePath);
            }

            return result;
        }

        public async Task<ImportResult> ImportUsersFromCsvAsync(string csvFilePath)
        {
            var result = new ImportResult { EntityType = "User" };

            try
            {
                if (!File.Exists(csvFilePath))
                {
                    result.ErrorMessage = $"File not found: {csvFilePath}";
                    return result;
                }

                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<StockContext>();

                var lines = await File.ReadAllLinesAsync(csvFilePath);

                for (int i = 1; i < lines.Length; i++)
                {
                    try
                    {
                        var values = ParseCsvLine(lines[i]);

                        var user = new User
                        {
                            Email = values[2],
                            FirstName = values[4],
                            LastName = values[5],
                            Role = values[6],
                            IsActive = bool.Parse(values[7]),
                            CreatedAt = DateTime.Parse(values[8])
                        };

                        context.Users.Add(user);
                        await context.SaveChangesAsync();

                        // Publier événement RabbitMQ
                        await _rabbitMQService.PublishEventAsync("user.created", new
                        {
                            UserId = user.Id,
                            Name = $"{user.FirstName} {user.LastName}",
                            Email = user.Email,
                            Role = user.Role,
                            IsActive = user.IsActive
                        }, "User", user.Id);

                        result.SuccessCount++;

                        // Délai pour simuler le streaming
                        await Task.Delay(200);
                    }
                    catch (Exception ex)
                    {
                        result.FailureCount++;
                        result.Errors.Add($"Line {i}: {ex.Message}");
                        _logger.LogWarning(ex, "Failed to import user at line {Line}", i);
                    }
                }
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                _logger.LogError(ex, "Failed to import users from {FilePath}", csvFilePath);
            }

            return result;
        }

        public async Task<ImportResult> ImportOrdersFromCsvAsync(string csvFilePath)
        {
            var result = new ImportResult { EntityType = "Order" };
            // Implementation similaire pour les commandes
            // Pour la démonstration, on retourne un résultat vide
            result.SuccessCount = 0;
            return result;
        }

        public async Task<ImportResult> StreamDataUpdatesAsync(int batchSize = 10)
        {
            var result = new ImportResult { EntityType = "StreamingUpdate" };

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<StockContext>();

                var products = await context.Products
                    .Include(p => p.Supplier)
                    .Take(batchSize)
                    .ToListAsync();

                foreach (var product in products)
                {
                    // Simuler des mises à jour de stock aléatoires
                    var random = new Random();
                    var stockChange = random.Next(-10, 20);
                    var oldStock = product.StockQuantity;
                    product.StockQuantity = Math.Max(0, product.StockQuantity + stockChange);

                    // Publier mouvement de stock
                    await _rabbitMQService.PublishEventAsync("stock.adjusted", new
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        OldQuantity = oldStock,
                        NewQuantity = product.StockQuantity,
                        Change = stockChange,
                        Reason = "Automated adjustment",
                        UserId = 1 // Système
                    }, "Product", product.Id);

                    // Vérifier les seuils
                    if (product.StockQuantity <= product.MinimumStock && oldStock > product.MinimumStock)
                    {
                        await _rabbitMQService.PublishEventAsync("stock.low_threshold", new
                        {
                            ProductId = product.Id,
                            ProductName = product.Name,
                            CurrentStock = product.StockQuantity,
                            MinimumStock = product.MinimumStock,
                            Severity = product.StockQuantity == 0 ? "CRITICAL" : "WARNING"
                        }, "Product", product.Id);
                    }

                    result.SuccessCount++;
                    await Task.Delay(300); // Délai entre les mises à jour
                }

                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                _logger.LogError(ex, "Failed to stream data updates");
            }

            return result;
        }

        public async Task<ImportResult> SimulateRealtimeUpdatesAsync(int durationMinutes = 5)
        {
            var result = new ImportResult { EntityType = "RealtimeSimulation" };
            var endTime = DateTime.UtcNow.AddMinutes(durationMinutes);

            _logger.LogInformation("Starting realtime simulation for {Duration} minutes", durationMinutes);

            try
            {
                while (DateTime.UtcNow < endTime)
                {
                    // Simuler différents types d'événements
                    var eventType = new Random().Next(1, 6);

                    switch (eventType)
                    {
                        case 1: // Commande créée
                            await SimulateOrderCreated();
                            break;
                        case 2: // Stock ajusté
                            await SimulateStockAdjustment();
                            break;
                        case 3: // Connexion utilisateur
                            await SimulateUserLogin();
                            break;
                        case 4: // Produit mis à jour
                            await SimulateProductUpdate();
                            break;
                        case 5: // Alerte système
                            await SimulateSystemAlert();
                            break;
                    }

                    result.SuccessCount++;

                    // Attendre entre 1 et 10 secondes avant le prochain événement
                    var delaySeconds = new Random().Next(1, 11);
                    await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
                }
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                _logger.LogError(ex, "Error during realtime simulation");
            }

            _logger.LogInformation("Realtime simulation completed. Generated {Count} events", result.SuccessCount);
            return result;
        }

        private async Task SimulateOrderCreated()
        {
            var orderId = new Random().Next(1000, 9999);
            await _rabbitMQService.PublishEventAsync("order.created", new
            {
                OrderId = orderId,
                OrderNumber = $"CMD-{DateTime.Now:yyyyMMdd}-{orderId}",
                TotalAmount = new Random().Next(50, 1000),
                ItemsCount = new Random().Next(1, 10),
                SupplierId = new Random().Next(1, 15),
                CreatedBy = new Random().Next(1, 20)
            }, "Order", orderId);
        }

        private async Task SimulateStockAdjustment()
        {
            var productId = new Random().Next(1, 50);
            var adjustment = new Random().Next(-20, 30);

            await _rabbitMQService.PublishEventAsync("stock.adjusted", new
            {
                ProductId = productId,
                Quantity = adjustment,
                Reason = "Automated stock adjustment",
                UserId = 1
            }, "Product", productId);
        }

        private async Task SimulateUserLogin()
        {
            var userId = new Random().Next(1, 20);

            await _rabbitMQService.PublishEventAsync("user.login", new
            {
                UserId = userId,
                IpAddress = $"192.168.1.{new Random().Next(1, 254)}",
                UserAgent = "StockManagement.App/1.0",
                SessionId = Guid.NewGuid()
            }, "User", userId);
        }

        private async Task SimulateProductUpdate()
        {
            var productId = new Random().Next(1, 50);

            await _rabbitMQService.PublishEventAsync("product.updated", new
            {
                ProductId = productId,
                UpdatedFields = new[] { "Price", "Description" },
                UserId = new Random().Next(1, 20)
            }, "Product", productId);
        }

        private async Task SimulateSystemAlert()
        {
            var alertTypes = new[] { "LOW_STOCK", "HIGH_DEMAND", "SUPPLIER_DELAY", "SYSTEM_MAINTENANCE" };
            var severities = new[] { "INFO", "WARNING", "CRITICAL" };

            await _rabbitMQService.PublishAsync("stock.alerts", "system_alert", new
            {
                AlertId = Guid.NewGuid(),
                Type = alertTypes[new Random().Next(alertTypes.Length)],
                Message = "System generated alert for monitoring",
                Severity = severities[new Random().Next(severities.Length)],
                Timestamp = DateTime.UtcNow
            });
        }
    }

    public class ImportResult
    {
        public string EntityType { get; set; } = string.Empty;
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public List<string> Errors { get; set; } = new();
        public string? ErrorMessage { get; set; }
        public TimeSpan Duration { get; set; }

        public bool IsSuccess => string.IsNullOrEmpty(ErrorMessage) && FailureCount == 0;
    }
}