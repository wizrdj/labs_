using SaFit.Domain;

namespace SaFit.Application.DTOs;

public class AuditLogDto
{
    public Guid Id { get; set; }
    public SecurityEventType EventType { get; set; }
    public Guid? UserId { get; set; }
    public string? Email { get; set; }
    public string IpAddress { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? Details { get; set; }
    public DateTime Timestamp { get; set; }
}

public class AuditQueryParameters
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public SecurityEventType? EventType { get; set; }
    public bool? Success { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? SortOrder { get; set; } = "desc";
}

// Подозрительная активность: много неудачных входов с одного IP или на один email за окно времени.
public class SuspiciousActivityDto
{
    public string Key { get; set; } = string.Empty;      // IP или email
    public string Kind { get; set; } = string.Empty;     // "ip" | "email"
    public int FailedAttempts { get; set; }
    public DateTime LastAttemptAt { get; set; }
}
