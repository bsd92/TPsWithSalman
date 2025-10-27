namespace ProductApi.Messaging;

public class RabbitMQConfig
{
    public string Host { get; set; } = "localhost";
    public string Username { get; set; } = "admin";
    public string Password { get; set; } = "secret";
    public int Port { get; set; } = 5672;
}
