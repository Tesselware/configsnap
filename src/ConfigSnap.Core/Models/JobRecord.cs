namespace ConfigSnap.Core.Models;

public sealed class JobRecord
{
    public string Id { get; init; } = string.Empty;
    public string JobType { get; init; } = string.Empty;
    public string ProfileId { get; init; } = string.Empty;
    public string? SnapshotId { get; init; }
    public string Status { get; init; } = "Выполняется";
    public string Detail { get; init; } = string.Empty;
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset? FinishedAt { get; init; }
    public string? ErrorMessage { get; init; }
}
