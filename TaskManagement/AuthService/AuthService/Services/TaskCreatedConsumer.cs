
using AuthService.Data;
using AuthService.Hubs;
using AuthService.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace AuthService.Services;

public class TaskCreatedConsumer : BackgroundService
{
    private readonly IHubContext<NotificationHub> _hub;
    private readonly IServiceScopeFactory _scopeFactory;

    public TaskCreatedConsumer(
        IHubContext<NotificationHub> hub,
        IServiceScopeFactory scopeFactory)
    {
        _hub = hub;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = "localhost",
            Port = 5672,
            UserName = "guest",
            Password = "guest"
        };

        await using var connection =
            await factory.CreateConnectionAsync(stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: "task-created",
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (sender, args) =>
        {
            var message = Encoding.UTF8.GetString(
                args.Body.ToArray());

            using var document = JsonDocument.Parse(message);

            var eventId = document.RootElement
                .GetProperty("EventId")
                .GetGuid();

            using var scope = _scopeFactory.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AuthDbContext>();

            var alreadyProcessed = await context.ProcessedMessages
                .AnyAsync(m => m.EventId == eventId);

            if (alreadyProcessed)
            {
                Console.WriteLine($"Duplicate event ignored: {eventId}");

                await channel.BasicAckAsync(
                    args.DeliveryTag,
                    multiple: false);

                return;
            }

            Console.WriteLine("Task created event received!");
            Console.WriteLine(message);

            var userId = document.RootElement
                .GetProperty("UserId")
                .GetString();

            if (!string.IsNullOrEmpty(userId))
            {
                await _hub.Clients.User(userId).SendAsync(
                    "ReceiveNotification",
                    message,
                    stoppingToken);
            }

            // We'll save the EventId here in the next step.
            context.ProcessedMessages.Add(new ProcessedMessage
            {
                EventId = eventId
            });

            await context.SaveChangesAsync(stoppingToken);

            await channel.BasicAckAsync(
                args.DeliveryTag,
                multiple: false);

            Console.WriteLine($"Event processed: {eventId}");
        };
        await channel.BasicConsumeAsync(
            queue: "task-created",
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        Console.WriteLine("AuthService is listening for task-created events!");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
