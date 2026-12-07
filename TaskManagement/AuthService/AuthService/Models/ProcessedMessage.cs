using System.ComponentModel.DataAnnotations;

namespace AuthService.Models;

public class ProcessedMessage
{
    [Key]

    public Guid EventId { get; set; }
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}