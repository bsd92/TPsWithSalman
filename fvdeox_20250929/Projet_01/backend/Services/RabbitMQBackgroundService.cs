using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace StockManagement.Services
{
    public class RabbitMQBackgroundService : BackgroundService
    {
        private readonly ILogger<RabbitMQBackgroundService> _logger;
        private readonly IRabbitMQService _rabbitMQService;
        private readonly IServiceScopeFactory _scopeFactory;

        public RabbitMQBackgroundService(
            ILogger<RabbitMQBackgroundService> logger,
            IRabbitMQService rabbitMQService,
            IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _rabbitMQService = rabbitMQService;
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("RabbitMQ Background Service starting...");

            try
            {
                // Démarrer les consumers pour différents types d'événements
                StartConsumers();

                _logger.LogInformation("RabbitMQ Background Service started successfully");

                // Maintenir le service en marche
                while (!stoppingToken.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("RabbitMQ Background Service is stopping due to cancellation");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RabbitMQ Background Service encountered an error");
                throw; // Permettre au service de redémarrer
            }
            finally
            {
                _logger.LogInformation("RabbitMQ Background Service stopped");
            }
        }

        private void StartConsumers()
        {
            try
            {
                // Déclarer et binder les queues aux exchanges
                _rabbitMQService.DeclareAndBindQueue("stock.events.queue", "stock.events", "#");
                _rabbitMQService.DeclareAndBindQueue("stock.notifications.queue", "stock.notifications", "");
                _rabbitMQService.DeclareAndBindQueue("stock.alerts.queue", "stock.alerts", "critical");
                _rabbitMQService.DeclareAndBindQueue("stock.alerts.low", "stock.alerts", "low");
                _rabbitMQService.DeclareAndBindQueue("stock.alerts.medium", "stock.alerts", "medium");
                _rabbitMQService.DeclareAndBindQueue("stock.alerts.high", "stock.alerts", "high");

                _logger.LogInformation("All queues declared and bound successfully");

                // Consumer pour les événements de stock
                _rabbitMQService.StartConsumer("stock.events.queue", async (message) =>
                {
                    using var scope = _scopeFactory.CreateScope();
                    var eventProcessingService = scope.ServiceProvider.GetRequiredService<IEventProcessingService>();
                    await eventProcessingService.ProcessStockEventAsync(message);
                });

                // Consumer pour les notifications
                _rabbitMQService.StartConsumer("stock.notifications.queue", async (message) =>
                {
                    using var scope = _scopeFactory.CreateScope();
                    var eventProcessingService = scope.ServiceProvider.GetRequiredService<IEventProcessingService>();
                    await eventProcessingService.ProcessNotificationEventAsync(message);
                });

                // Consumer pour les alertes
                _rabbitMQService.StartConsumer("stock.alerts.queue", async (message) =>
                {
                    using var scope = _scopeFactory.CreateScope();
                    var eventProcessingService = scope.ServiceProvider.GetRequiredService<IEventProcessingService>();
                    await eventProcessingService.ProcessAlertEventAsync(message);
                });

                _logger.LogInformation("All RabbitMQ consumers started successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start RabbitMQ consumers");
                throw;
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("RabbitMQ Background Service is stopping...");

            // Arrêter tous les consumers
            try
            {
                _rabbitMQService.StopConsumer("stock.events.queue");
                _rabbitMQService.StopConsumer("stock.notifications.queue");
                _rabbitMQService.StopConsumer("stock.alerts.queue");

                _logger.LogInformation("All RabbitMQ consumers stopped");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping RabbitMQ consumers");
            }

            await base.StopAsync(cancellationToken);
        }
    }
}