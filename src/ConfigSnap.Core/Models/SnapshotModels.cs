namespace ConfigSnap.Core.Models;

public sealed class SnapshotRecord
{
    public string Id { get; init; } = string.Empty;
    public string ProfileId { get; init; } = string.Empty;
    public string ProfileName { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string ArchivePath { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public long SizeBytes { get; init; }
    public int FileCount { get; init; }
    public string Status { get; init; } = "Готово";
    public bool IsSafetySnapshot { get; init; }
    public string? SourceSnapshotId { get; init; }
    public string? Notes { get; init; }
}

public sealed class SnapshotManifest
{
    public int SchemaVersion { get; init; } = 1;
    public string SnapshotId { get; init; } = string.Empty;
    public string ProfileId { get; init; } = string.Empty;
    public string ProfileName { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public List<ManifestPath> Paths { get; init; } = [];
    public List<ManifestFile> Files { get; init; } = [];
}

public sealed class ManifestPath
{
    public string Label { get; init; } = string.Empty;
    public string ConfiguredPath { get; init; } = string.Empty;
    public string ResolvedPath { get; init; } = string.Empty;
    public string ArchiveRoot { get; init; } = string.Empty;
}

public sealed class ManifestFile
{
    public string SourcePath { get; init; } = string.Empty;
    public string ArchivePath { get; init; } = string.Empty;
    public string RelativePath { get; init; } = string.Empty;
    public long SizeBytes { get; init; }
    public string Sha256 { get; init; } = string.Empty;
}

public enum RestoreChangeKind
{
    Create,
    Overwrite,
    Unchanged,
    MissingSource,
    Conflict
}

public sealed class RestoreChange
{
    public string TargetPath { get; init; } = string.Empty;
    public string ArchivePath { get; init; } = string.Empty;
    public RestoreChangeKind Kind { get; init; }
    public long SizeBytes { get; init; }
    public string? Detail { get; init; }
}

public sealed class RestorePreview
{
    public string SnapshotId { get; init; } = string.Empty;
    public string ProfileName { get; init; } = string.Empty;
    public IReadOnlyList<RestoreChange> Changes { get; init; } = [];
    public int CreateCount => Changes.Count(change => change.Kind == RestoreChangeKind.Create);
    public int OverwriteCount => Changes.Count(change => change.Kind == RestoreChangeKind.Overwrite);
    public int UnchangedCount => Changes.Count(change => change.Kind == RestoreChangeKind.Unchanged);
    public int ConflictCount => Changes.Count(change => change.Kind == RestoreChangeKind.Conflict);
    public bool HasBlockingConflicts => ConflictCount > 0;
}

public sealed class RestoreResult
{
    public string SnapshotId { get; init; } = string.Empty;
    public string? SafetySnapshotId { get; init; }
    public int RestoredCount { get; init; }
    public int SkippedCount { get; init; }
    public DateTimeOffset CompletedAt { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
