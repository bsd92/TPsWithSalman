using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StockManagement.API.Data;
using StockManagement.API.Models;

namespace StockManagement.Services
{
    public interface IEventProcessingService
    {
        Task ProcessStockEventAsync(string message);
        Task ProcessNotificationEventAsync(string message);
        Task ProcessAlertEventAsync(string message);
    }

    public class EventProcessingService : IEventProcessingService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<EventProcessingService> _logger;
        private readonly IRabbitMQService _rabbitMQService;

        public EventProcessingService(
            IServiceScopeFactory scopeFactory,
            ILogger<EventProcessingService> logger,
            IRabbitMQService rabbitMQService)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _rabbitMQService = rabbitMQService;
        }

        public async Task ProcessStockEventAsync(string message)
        {
            try
            {
                var stockEvent = JsonSerializer.Deserialize<StockEvent>(message);
                if (stockEvent == null)
                {
                    _logger.LogWarning("Failed to deserialize stock event: {Message}", message);
                    return;
                }

                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<StockContext>();

                await ProcessEventByType(stockEvent, context);

                _logger.LogInformation("Processed stock event: {EventType} for {EntityType} {EntityId}",
                    stockEvent.EventType, stockEvent.EntityType, stockEvent.EntityId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing stock event: {Message}", message);
                throw;
            }
        }

        private async Task ProcessEventByType(StockEvent stockEvent, StockContext context)
        {
            switch (stockEvent.EventType.ToLower())
            {
                case "product.created":
                case "product.updated":
                    await HandleProductEvent(stockEvent, context);
                    break;

                case "order.created":
                case "order.updated":
                    await HandleOrderEvent(stockEvent, context);
                    break;

                case "stock.adjusted":
                    await HandleStockAdjustment(stockEvent, context);
                    break;

                case "supplier.updated":
                    await HandleSupplierEvent(stockEvent, context);
                    break;

                case "user.login":
                case "user.logout":
                    await HandleUserEvent(stockEvent, context);
                    break;

                default:
                    _logger.LogInformation("Unknown event type: {EventType}", stockEvent.EventType);
                    break;
            }
        }

        private async Task HandleProductEvent(StockEvent stockEvent, StockContext context)
        {
            if (stockEvent.EntityId.HasValue)
            {
                var product = await context.Products
                    .Include(p => p.Supplier)
                    .FirstOrDefaultAsync(p => p.Id == stockEvent.EntityId.Value);

                if (product != null)
                {
                    // Vérifier le niveau de stock
                    await CheckStockLevels(product, context);

                    // Publier une notification si nécessaire
                    if (product.StockQuantity <= product.MinimumStock)
                    {
                        await PublishLowStockAlert(product);
                    }
                }
            }
        }

        private async Task HandleOrderEvent(StockEvent stockEvent, StockContext context)
        {
            if (stockEvent.EntityId.HasValue)
            {
                var order = await context.Orders
                    .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Product)
                    .FirstOrDefaultAsync(o => o.Id == stockEvent.EntityId.Value);

                if (order != null && stockEvent.EventType.ToLower() == "order.created")
                {
                    // Mettre à jour les stocks pour une nouvelle commande
                    await UpdateStockForOrder(order, context);

                    // Publier notification de nouvelle commande
                    await PublishOrderNotification(order);
                }
            }
        }

        private async Task HandleStockAdjustment(StockEvent stockEvent, StockContext context)
        {
            var data = JsonSerializer.Deserialize<JsonElement>(stockEvent.Data.ToString() ?? "{}");

            if (data.TryGetProperty("productId", out var productIdElement) &&
                productIdElement.TryGetInt32(out var productId))
            {
                var product = await context.Products.FindAsync(productId);
                if (product != null)
                {
                    // Créer un mouvement de stock
                    var stockMovement = new StockMovement
                    {
                        ProductId = productId,
                        MovementType = "ADJUSTMENT",
                        Quantity = data.TryGetProperty("quantity", out var qtyElement) && qtyElement.TryGetInt32(out var qty) ? qty : 0,
                        Notes = data.TryGetProperty("reason", out var reasonElement) ? reasonElement.GetString() : "Manual adjustment",
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = data.TryGetProperty("userId", out var userElement) && userElement.TryGetInt32(out var userId) ? userId : null
                    };

                    context.StockMovements.Add(stockMovement);
                    await context.SaveChangesAsync();

                    // Vérifier les niveaux de stock après ajustement
                    await CheckStockLevels(product, context);
                }
            }
        }

        private async Task HandleSupplierEvent(StockEvent stockEvent, StockContext context)
        {
            if (stockEvent.EntityId.HasValue)
            {
                var supplier = await context.Suppliers
                    .Include(s => s.Products)
                    .FirstOrDefaultAsync(s => s.Id == stockEvent.EntityId.Value);

                if (supplier != null)
                {
                    // Publier notification pour les produits du fournisseur
                    await PublishSupplierUpdateNotification(supplier);
                }
            }
        }

        private async Task HandleUserEvent(StockEvent stockEvent, StockContext context)
        {
            // Log des activités utilisateur
            var activityLog = new ActivityLog
            {
                UserId = stockEvent.EntityId,
                Action = stockEvent.EventType.ToUpper(),
                EntityType = "User",
                EntityId = stockEvent.EntityId,
                IpAddress = "system",
                UserAgent = "Event Processing Service",
                CreatedAt = DateTime.UtcNow
            };

            context.ActivityLogs.Add(activityLog);
            await context.SaveChangesAsync();
        }

        private async Task CheckStockLevels(Product product, StockContext context)
        {
            if (product.StockQuantity <= 0)
            {
                await PublishOutOfStockAlert(product);
            }
            else if (product.StockQuantity <= product.MinimumStock)
            {
                await PublishLowStockAlert(product);
            }
        }

        private async Task UpdateStockForOrder(Order order, StockContext context)
        {
            foreach (var item in order.OrderItems)
            {
                var product = item.Product;
                if (product != null)
                {
                    // Réduire le stock
                    product.StockQuantity -= item.Quantity;

                    // Créer un mouvement de stock
                    var stockMovement = new StockMovement
                    {
                        ProductId = product.Id,
                        MovementType = "OUT",
                        Quantity = -item.Quantity,
                        Reference = $"ORDER-{order.Id}",
                        Notes = $"Order {order.OrderNumber}",
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = order.CreatedBy
                    };

                    context.StockMovements.Add(stockMovement);
                }
            }

            await context.SaveChangesAsync();
        }

        private async Task PublishLowStockAlert(Product product)
        {
            var alert = new AlertEvent
            {
                AlertId = Guid.NewGuid(),
                AlertType = "LOW_STOCK",
                Message = $"Stock faible pour le produit {product.Name} (SKU: {product.SKU}). Stock actuel: {product.StockQuantity}, minimum: {product.MinimumStock}",
                Severity = "WARNING",
                ProductId = product.Id,
                Metadata = new Dictionary<string, object>
                {
                    ["current_stock"] = product.StockQuantity,
                    ["minimum_stock"] = product.MinimumStock,
                    ["product_name"] = product.Name,
                    ["sku"] = product.SKU
                },
                Timestamp = DateTime.UtcNow,
                RequiresAction = true
            };

            await _rabbitMQService.PublishAsync("stock.alerts", "low_stock", alert);
        }

        private async Task PublishOutOfStockAlert(Product product)
        {
            var alert = new AlertEvent
            {
                AlertId = Guid.NewGuid(),
                AlertType = "OUT_OF_STOCK",
                Message = $"Rupture de stock pour le produit {product.Name} (SKU: {product.SKU})",
                Severity = "CRITICAL",
                ProductId = product.Id,
                Metadata = new Dictionary<string, object>
                {
                    ["product_name"] = product.Name,
                    ["sku"] = product.SKU
                },
                Timestamp = DateTime.UtcNow,
                RequiresAction = true
            };

            await _rabbitMQService.PublishAsync("stock.alerts", "out_of_stock", alert);
        }

        private async Task PublishOrderNotification(Order order)
        {
            var notification = new NotificationEvent
            {
                NotificationId = Guid.NewGuid(),
                Type = "ORDER_CREATED",
                Message = $"Nouvelle commande créée: {order.OrderNumber} - {order.TotalAmount:C}",
                Severity = "INFO",
                Data = new Dictionary<string, object>
                {
                    ["order_id"] = order.Id,
                    ["order_number"] = order.OrderNumber,
                    ["total_amount"] = order.TotalAmount,
                    ["items_count"] = order.OrderItems.Count
                },
                Timestamp = DateTime.UtcNow,
                UserIds = new List<int>() // Tous les managers/admins
            };

            await _rabbitMQService.PublishAsync("stock.notifications", "", notification);
        }

        private async Task PublishSupplierUpdateNotification(Supplier supplier)
        {
            var notification = new NotificationEvent
            {
                NotificationId = Guid.NewGuid(),
                Type = "SUPPLIER_UPDATED",
                Message = $"Fournisseur mis à jour: {supplier.Name}",
                Severity = "INFO",
                Data = new Dictionary<string, object>
                {
                    ["supplier_id"] = supplier.Id,
                    ["supplier_name"] = supplier.Name,
                    ["products_count"] = supplier.Products?.Count ?? 0
                },
                Timestamp = DateTime.UtcNow
            };

            await _rabbitMQService.PublishAsync("stock.notifications", "", notification);
        }

        public async Task ProcessNotificationEventAsync(string message)
        {
            try
            {
                var notification = JsonSerializer.Deserialize<NotificationEvent>(message);
                if (notification == null)
                {
                    _logger.LogWarning("Failed to deserialize notification event: {Message}", message);
                    return;
                }

                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<StockContext>();

                // Ici vous pourriez stocker la notification en base de données
                // ou l'envoyer via SignalR pour les notifications temps réel

                _logger.LogInformation("Processed notification: {Type} - {Message}",
                    notification.Type, notification.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing notification event: {Message}", message);
                throw;
            }
        }

        public async Task ProcessAlertEventAsync(string message)
        {
            try
            {
                var alert = JsonSerializer.Deserialize<AlertEvent>(message);
                if (alert == null)
                {
                    _logger.LogWarning("Failed to deserialize alert event: {Message}", message);
                    return;
                }

                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<StockContext>();

                // Stocker l'alerte en base de données
                var alertEntity = new Alert
                {
                    Type = alert.AlertType,
                    Message = alert.Message,
                    Severity = alert.Severity,
                    ProductId = alert.ProductId,
                    SupplierId = alert.SupplierId,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                };

                context.Alerts.Add(alertEntity);
                await context.SaveChangesAsync();

                _logger.LogInformation("Processed alert: {Type} - {Message}",
                    alert.AlertType, alert.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing alert event: {Message}", message);
                throw;
            }
        }
    }
}