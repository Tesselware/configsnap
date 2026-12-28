using System.Text;
using ConfigSnap.Core.Models;
using ConfigSnap.Core.Persistence;
using ConfigSnap.Core.Services;
using Xunit;

namespace ConfigSnap.Core.Tests;

public sealed class SnapshotManagerTests
{
    [Fact]
    public async Task Create_preview_restore_and_undo_persist_snapshot()
    {
        var root = Path.Combine(Path.GetTempPath(), $"configsnap-integration-{Guid.NewGuid():N}");
        var source = Path.Combine(root, "source");
        var storage = Path.Combine(root, "storage");
        Directory.CreateDirectory(source);

        try
        {
            var settingsPath = Path.Combine(source, "settings.json");
            await File.WriteAllTextAsync(settingsPath, "original", Encoding.UTF8);

            var profile = new AppProfile
            {
                Id = "integration-profile",
                Name = "Integration App",
                Publisher = "Tesselware",
                Category = "Tests",
                Description = "Integration fixture",
                Paths = [new PathRule { Label = "Profile", Path = source }]
            };

            var database = new ConfigSnapDatabase(Path.Combine(storage, "configsnap.db"));
            database.Initialize();
            database.UpsertProfiles([profile]);
            var persistedProfile = Assert.Single(database.LoadProfiles());
            Assert.Equal(profile.Id, persistedProfile.Id);
            Assert.Equal(source, Path.GetFullPath(persistedProfile.Paths[0].Path));
            var manager = new SnapshotManager(database, storage);

            var snapshot = await manager.CreateSnapshotAsync(profile, "Initial");
            Assert.True(File.Exists(snapshot.ArchivePath));
            Assert.Equal(1, snapshot.FileCount);
            Assert.Single(database.LoadSnapshots());

            await File.WriteAllTextAsync(settingsPath, "changed", Encoding.UTF8);
            var preview = await manager.PreviewRestoreAsync(snapshot);
            Assert.Equal(1, preview.OverwriteCount);
            Assert.Equal(0, preview.ConflictCount);

            var restore = await manager.RestoreAsync(snapshot);
            Assert.NotNull(restore.SafetySnapshotId);
            Assert.Equal("original", await File.ReadAllTextAsync(settingsPath));
            Assert.Equal(2, database.LoadSnapshots().Count);

            await File.WriteAllTextAsync(settingsPath, "again", Encoding.UTF8);
            var safetySnapshot = database.GetSnapshot(restore.SafetySnapshotId!);
            Assert.NotNull(safetySnapshot);
            await manager.RestoreAsync(safetySnapshot!, createSafetySnapshot: false);
            Assert.Equal("changed", await File.ReadAllTextAsync(settingsPath));

            manager.DeleteSnapshot(snapshot);
            Assert.False(File.Exists(snapshot.ArchivePath));
            Assert.Null(database.GetSnapshot(snapshot.Id));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [Fact]
    public void Database_round_trips_jobs_and_settings()
    {
        var root = Path.Combine(Path.GetTempPath(), $"configsnap-db-{Guid.NewGuid():N}");
        try
        {
            var database = new ConfigSnapDatabase(Path.Combine(root, "configsnap.db"));
            database.Initialize();
            database.SetSetting("retention", "5");
            database.InsertJob(new JobRecord
            {
                Id = "job-1",
                JobType = "snapshot",
                ProfileId = "profile-1",
                Status = "Готово",
                Detail = "Done",
                StartedAt = DateTimeOffset.UtcNow
            });

            Assert.Equal("5", database.GetSetting("retention"));
            var job = Assert.Single(database.LoadJobs());
            Assert.Equal("job-1", job.Id);
            Assert.Equal("Готово", job.Status);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [Fact]
    public void Database_deletes_custom_profile_and_cascade_rules()
    {
        var root = Path.Combine(Path.GetTempPath(), $"configsnap-profile-{Guid.NewGuid():N}");
        try
        {
            var database = new ConfigSnapDatabase(Path.Combine(root, "configsnap.db"));
            database.Initialize();
            database.UpsertProfiles([
                new AppProfile
                {
                    Id = "custom-profile",
                    Name = "Custom",
                    Publisher = "User",
                    Category = "Custom",
                    Description = "Custom",
                    Paths = [new PathRule { Label = "Path", Path = root }]
                }
            ]);

            database.DeleteProfile("custom-profile");

            Assert.Empty(database.LoadProfiles());
            Assert.Null(database.GetProfile("custom-profile"));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
