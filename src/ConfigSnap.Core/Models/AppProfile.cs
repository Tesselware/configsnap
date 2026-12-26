namespace ConfigSnap.Core.Models;

public sealed class AppProfile
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Publisher { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public List<PathRule> Paths { get; init; } = [];
}

public sealed class PathRule
{
    public string Label { get; init; } = string.Empty;
    public string Path { get; init; } = string.Empty;
    public string? IncludeGlob { get; init; }
    public string? ExcludeGlob { get; init; }
}
