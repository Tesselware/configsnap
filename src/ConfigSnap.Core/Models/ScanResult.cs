namespace ConfigSnap.Core.Models;

public enum ScanStatus
{
    NotChecked,
    Found,
    Missing,
    Error
}

public sealed class PathScanResult
{
    public string Label { get; init; } = string.Empty;
    public string ConfiguredPath { get; init; } = string.Empty;
    public string ResolvedPath { get; init; } = string.Empty;
    public ScanStatus Status { get; init; }
    public int FileCount { get; init; }
    public long SizeBytes { get; init; }
    public bool IsTruncated { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed class AppScanResult
{
    public string AppId { get; init; } = string.Empty;
    public ScanStatus Status { get; init; }
    public IReadOnlyList<PathScanResult> Paths { get; init; } = [];
    public DateTimeOffset CompletedAt { get; init; } = DateTimeOffset.UtcNow;
    public int FileCount => Paths.Sum(path => path.FileCount);
    public long SizeBytes => Paths.Sum(path => path.SizeBytes);
    public bool IsTruncated => Paths.Any(path => path.IsTruncated);
}
