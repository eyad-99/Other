using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using System.Security.Claims;
using System.Text.Json;
using TaskService.Data;
using TaskService.Models;
using TaskService.Protos;
using TaskService.Services;

namespace TaskService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class TasksController : ControllerBase
{
    private readonly TaskDbContext _context;
    private readonly RabbitPublisher _publisher;
    private readonly IConnectionMultiplexer _redis;


    public TasksController(
       TaskDbContext context,
       RabbitPublisher publisher,
        IConnectionMultiplexer redis)
    {
        _context = context;
        _publisher = publisher;
        _redis = redis;
    }

    // Create task
    [HttpPost]
    public async Task<IActionResult> Create(CreateTaskRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var task = new TaskItem
        {
            Title = request.Title,
            Description = request.Description,
            UserId = userId!
        };

        _context.Tasks.Add(task);

        // Save task first to generate its ID
        await _context.SaveChangesAsync();

        var eventId = Guid.NewGuid();

        var outboxMessage = new OutboxMessage
        {
            Type = "TaskCreated",
            Content = JsonSerializer.Serialize(new
            {
                EventId = eventId,
                TaskId = task.Id,
                Title = task.Title,
                UserId = task.UserId
            })
        };

        _context.OutboxMessages.Add(outboxMessage);

        // Save the event
        await _context.SaveChangesAsync();

        // Commit both changes together
        await transaction.CommitAsync();

        await _redis.GetDatabase()
            .KeyDeleteAsync($"tasks:{task.UserId}");

        return Ok(task);
    }
    // Get current user's tasks
    [HttpGet]
    public async Task<IActionResult> GetTasks()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var db = _redis.GetDatabase();

        // Create a separate cache key for each user
        var cacheKey = $"tasks:{userId}";

        // 1. Check Redis
        var cachedTasks = await db.StringGetAsync(cacheKey);

        if (!cachedTasks.IsNullOrEmpty)
        {
            var tasks = JsonSerializer.Deserialize<List<TaskItem>>(
                cachedTasks.ToString());

            Console.WriteLine("Getting tasks from Redis");

            return Ok(tasks);
        }

        // 2. Cache miss: get tasks from SQL Server
        var tasksFromDatabase = await _context.Tasks
            .Where(t => t.UserId == userId)
            .ToListAsync();

        // 3. Save tasks in Redis for 5 minutes
        var json = JsonSerializer.Serialize(tasksFromDatabase);

        await db.StringSetAsync(
            cacheKey,
            json,
            TimeSpan.FromMinutes(5));

        Console.WriteLine("Getting tasks from SQL Server");

        return Ok(tasksFromDatabase);
    }

    // Complete task
    [HttpPut("{id}/complete")]
    public async Task<IActionResult> Complete(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var task = await _context.Tasks
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

        if (task == null)
            return NotFound();

        task.IsCompleted = true;

        await _context.SaveChangesAsync();
        await _redis.GetDatabase() .KeyDeleteAsync($"tasks:{task.UserId}");

        return Ok(task);
    }
    [HttpGet("redis-test")]
    public async Task<IActionResult> RedisTest()
    {
        var db = _redis.GetDatabase();

        await db.StringSetAsync("test-key", "Hello Redis!");

        var value = await db.StringGetAsync("test-key");

        return Ok(value.ToString());
    }
}

public record CreateTaskRequest(string Title, string? Description);