using System;
using System.Collections.Generic;

namespace MedicHp.Application.Common;

public class SystemLogEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Level { get; set; } = "INFO"; // INFO, WARN, ERROR, AUDIT
    public string Category { get; set; } = "System";
    public string Message { get; set; } = string.Empty;
    public string? Details { get; set; }
}

public interface ISystemLogService
{
    void Log(string level, string category, string message, string? details = null);
    IEnumerable<SystemLogEntry> GetLogs(string? level = null, string? search = null, int limit = 100);
    void Clear();
}
