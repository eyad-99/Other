using Microsoft.EntityFrameworkCore;
using TaskService.Data;

namespace TaskService.Services;

public class OutboxBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public OutboxBackgroundService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<TaskDbContext>();

                var publisher = scope.ServiceProvider
                    .GetRequiredService<RabbitPublisher>();

                var messages = await context.OutboxMessages
                    .Where(m => m.ProcessedAt == null)
                    .OrderBy(m => m.Id)
                    .ToListAsync(stoppingToken);

                foreach (var message in messages)
                {
                    await publisher.PublishMessageAsync(message.Content);

                    message.ProcessedAt = DateTime.UtcNow;

                    await context.SaveChangesAsync(stoppingToken);

                    Console.WriteLine(
                        $"Outbox message {message.Id} published!");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Outbox error: {ex.Message}");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}