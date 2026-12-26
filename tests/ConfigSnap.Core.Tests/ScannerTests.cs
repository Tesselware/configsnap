using ConfigSnap.Core.Models;
using ConfigSnap.Core.Services;
using Xunit;

namespace ConfigSnap.Core.Tests;

public sealed class AppCatalogServiceTests
{
    [Fact]
    public void Parse_reads_profile_and_path_rule()
    {
        const string json = """
            [
              {
                "id": "test-app",
                "name": "Test App",
                "publisher": "Tesselware",
                "category": "Tests",
                "description": "Fixture",
                "paths": [
                  { "label": "Profile", "path": "%APPDATA%\\Test App" }
                ]
              }
            ]
            """;

        var profiles = new AppCatalogService().Parse(json);

        Assert.Single(profiles);
        Assert.Equal("test-app", profiles[0].Id);
        Assert.Single(profiles[0].Paths);
        Assert.Equal("Profile", profiles[0].Paths[0].Label);
    }

    [Fact]
    public void Resolve_expands_windows_environment_variable()
    {
        var resolved = PathResolver.Resolve("%TEMP%\\ConfigSnap-Test");
        var temp = Environment.GetEnvironmentVariable("TEMP") ?? string.Empty;

        Assert.False(string.IsNullOrWhiteSpace(resolved));
        Assert.StartsWith(temp, resolved, StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class ConfigurationScannerTests
{
    [Fact]
    public async Task Scan_reads_files_without_changing_fixture()
    {
        var root = Path.Combine(Path.GetTempPath(), $"configsnap-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "settings.json"), "{}");
            Directory.CreateDirectory(Path.Combine(root, "nested"));
            await File.WriteAllTextAsync(Path.Combine(root, "nested", "profile.json"), "{}");

            var profile = new AppProfile
            {
                Id = "scanner-test",
                Name = "Scanner Test",
                Paths = [new PathRule { Label = "Fixture", Path = root }]
            };

            var result = await new ConfigurationScanner().ScanAsync(profile);

            Assert.Equal(ScanStatus.Found, result.Status);
            Assert.Equal(2, result.FileCount);
            Assert.False(result.IsTruncated);
            Assert.True(Directory.Exists(root));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Scan_marks_missing_path_without_throwing()
    {
        var profile = new AppProfile
        {
            Id = "missing-test",
            Name = "Missing Test",
            Paths =
            [
                new PathRule
                {
                    Label = "Missing",
                    Path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))
                }
            ]
        };

        var result = await new ConfigurationScanner().ScanAsync(profile);

        Assert.Equal(ScanStatus.Missing, result.Status);
        Assert.Equal(0, result.FileCount);
    }
}
