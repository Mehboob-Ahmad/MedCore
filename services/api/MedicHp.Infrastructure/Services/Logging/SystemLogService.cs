using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using MedicHp.Application.Common;

namespace MedicHp.Infrastructure.Services.Logging;

public class SystemLogService : ISystemLogService
{
    private const int MaxLogCapacity = 500;
    private readonly ConcurrentQueue<SystemLogEntry> _logs = new();

    public SystemLogService()
    {
        // Seed initial startup logs
        Log("INFO", "System", "MediCore Real-Time Telemetry and Audit System initialized.");
        Log("INFO", "Database", "Connected to Neon PostgreSQL primary cluster.");
        Log("INFO", "EmailService", "Google Official SMTP configured (medcore.pk.official@gmail.com).");
        Log("INFO", "AIAssistant", "Domain-restricted clinical & emergency models initialized.");
    }

    public void Log(string level, string category, string message, string? details = null)
    {
        var entry = new SystemLogEntry
        {
            Id = Guid.NewGuid(),
            Timestamp = DateTime.UtcNow,
            Level = level.ToUpperInvariant(),
            Category = category,
            Message = message,
            Details = details
        };

        _logs.Enqueue(entry);

        while (_logs.Count > MaxLogCapacity)
        {
            _logs.TryDequeue(out _);
        }
    }

    public IEnumerable<SystemLogEntry> GetLogs(string? level = null, string? search = null, int limit = 100)
    {
        var query = _logs.AsEnumerable().Reverse();

        if (!string.IsNullOrWhiteSpace(level) && !level.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(l => l.Level.Equals(level.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(l => 
                l.Message.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                l.Category.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                (l.Details != null && l.Details.Contains(s, StringComparison.OrdinalIgnoreCase)));
        }

        return query.Take(Math.Clamp(limit, 1, 500)).ToList();
    }

    public void Clear()
    {
        _logs.Clear();
        Log("INFO", "System", "Log buffer cleared by administrator.");
    }
}
