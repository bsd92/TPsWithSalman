namespace StockManagement.API.Services
{
    public class NoopMessageService : IMessageService
    {
        public Task PublishAsync<T>(string queueName, T message)
        {
            // Ne fait rien - pour les tests sans RabbitMQ
            return Task.CompletedTask;
        }

        public Task SubscribeAsync<T>(string queueName, Func<T, Task> onMessageReceived)
        {
            // Ne fait rien - pour les tests sans RabbitMQ
            return Task.CompletedTask;
        }
    }
}