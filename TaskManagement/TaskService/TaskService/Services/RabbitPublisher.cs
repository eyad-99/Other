using System.Text;
using RabbitMQ.Client;

namespace TaskService.Services;

public class RabbitPublisher
{
    private readonly ConnectionFactory _factory = new()
    {
        HostName = "localhost",
        Port = 5672,
        UserName = "guest",
        Password = "guest"
    };

    public async Task PublishMessageAsync(string message)
    {
        await using var connection =
            await _factory.CreateConnectionAsync();

        await using var channel =
            await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: "task-created",
            durable: true,
            exclusive: false,
            autoDelete: false);

        var body = Encoding.UTF8.GetBytes(message);

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: "task-created",
            body: body);
    }
}