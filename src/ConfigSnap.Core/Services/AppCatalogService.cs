using System.Text.Json;
using ConfigSnap.Core.Models;

namespace ConfigSnap.Core.Services;

public sealed class AppCatalogService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    public async Task<IReadOnlyList<AppProfile>> LoadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(filePath);
        var profiles = await JsonSerializer.DeserializeAsync<List<AppProfile>>(stream, SerializerOptions, cancellationToken);
        return profiles is { Count: > 0 }
            ? profiles
            : throw new InvalidDataException("Каталог программ пуст.");
    }

    public IReadOnlyList<AppProfile> Parse(string json)
    {
        var profiles = JsonSerializer.Deserialize<List<AppProfile>>(json, SerializerOptions);
        return profiles is { Count: > 0 }
            ? profiles
            : throw new InvalidDataException("Каталог программ пуст.");
    }
}
