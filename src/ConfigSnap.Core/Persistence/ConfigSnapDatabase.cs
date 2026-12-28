using ConfigSnap.Core.Models;
using Microsoft.Data.Sqlite;

namespace ConfigSnap.Core.Persistence;

public sealed class ConfigSnapDatabase
{
    private readonly string _connectionString;

    public ConfigSnapDatabase(string databasePath)
    {
        DatabasePath = Path.GetFullPath(databasePath);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared,
            Pooling = false
        }.ToString();
    }

    public string DatabasePath { get; }

    public void Initialize()
    {
        var directory = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA foreign_keys = ON;

            CREATE TABLE IF NOT EXISTS profiles (
                id TEXT PRIMARY KEY,
                name TEXT NOT NULL,
                publisher TEXT NOT NULL,
                category TEXT NOT NULL,
                description TEXT NOT NULL,
                enabled INTEGER NOT NULL DEFAULT 1,
                created_at TEXT NOT NULL,
                updated_at TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS path_rules (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                profile_id TEXT NOT NULL,
                label TEXT NOT NULL,
                configured_path TEXT NOT NULL,
                include_glob TEXT NULL,
                exclude_glob TEXT NULL,
                FOREIGN KEY(profile_id) REFERENCES profiles(id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS snapshots (
                id TEXT PRIMARY KEY,
                profile_id TEXT NOT NULL,
                profile_name TEXT NOT NULL,
                label TEXT NOT NULL,
                archive_path TEXT NOT NULL,
                created_at TEXT NOT NULL,
                size_bytes INTEGER NOT NULL,
                file_count INTEGER NOT NULL,
                status TEXT NOT NULL,
                is_safety INTEGER NOT NULL DEFAULT 0,
                source_snapshot_id TEXT NULL,
                notes TEXT NULL
            );

            CREATE TABLE IF NOT EXISTS jobs (
                id TEXT PRIMARY KEY,
                job_type TEXT NOT NULL,
                profile_id TEXT NOT NULL,
                snapshot_id TEXT NULL,
                status TEXT NOT NULL,
                detail TEXT NOT NULL,
                started_at TEXT NOT NULL,
                finished_at TEXT NULL,
                error_message TEXT NULL
            );

            CREATE TABLE IF NOT EXISTS settings (
                key TEXT PRIMARY KEY,
                value TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS idx_snapshots_profile_created
                ON snapshots(profile_id, created_at DESC);
            CREATE INDEX IF NOT EXISTS idx_jobs_started
                ON jobs(started_at DESC);
            """;
        command.ExecuteNonQuery();
    }

    public void UpsertProfiles(IReadOnlyList<AppProfile> profiles)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        var now = DateTimeOffset.UtcNow.ToString("O");

        foreach (var profile in profiles)
        {
            using var profileCommand = connection.CreateCommand();
            profileCommand.Transaction = transaction;
            profileCommand.CommandText = """
                INSERT INTO profiles(id, name, publisher, category, description, enabled, created_at, updated_at)
                VALUES ($id, $name, $publisher, $category, $description, 1, $created_at, $updated_at)
                ON CONFLICT(id) DO UPDATE SET
                    name = excluded.name,
                    publisher = excluded.publisher,
                    category = excluded.category,
                    description = excluded.description,
                    updated_at = excluded.updated_at;
                """;
            profileCommand.Parameters.AddWithValue("$id", profile.Id);
            profileCommand.Parameters.AddWithValue("$name", profile.Name);
            profileCommand.Parameters.AddWithValue("$publisher", profile.Publisher);
            profileCommand.Parameters.AddWithValue("$category", profile.Category);
            profileCommand.Parameters.AddWithValue("$description", profile.Description);
            profileCommand.Parameters.AddWithValue("$created_at", now);
            profileCommand.Parameters.AddWithValue("$updated_at", now);
            profileCommand.ExecuteNonQuery();

            using var deleteRules = connection.CreateCommand();
            deleteRules.Transaction = transaction;
            deleteRules.CommandText = "DELETE FROM path_rules WHERE profile_id = $profile_id;";
            deleteRules.Parameters.AddWithValue("$profile_id", profile.Id);
            deleteRules.ExecuteNonQuery();

            foreach (var rule in profile.Paths)
            {
                using var ruleCommand = connection.CreateCommand();
                ruleCommand.Transaction = transaction;
                ruleCommand.CommandText = """
                    INSERT INTO path_rules(profile_id, label, configured_path, include_glob, exclude_glob)
                    VALUES ($profile_id, $label, $configured_path, $include_glob, $exclude_glob);
                    """;
                ruleCommand.Parameters.AddWithValue("$profile_id", profile.Id);
                ruleCommand.Parameters.AddWithValue("$label", rule.Label);
                ruleCommand.Parameters.AddWithValue("$configured_path", rule.Path);
                ruleCommand.Parameters.AddWithValue("$include_glob", (object?)rule.IncludeGlob ?? DBNull.Value);
                ruleCommand.Parameters.AddWithValue("$exclude_glob", (object?)rule.ExcludeGlob ?? DBNull.Value);
                ruleCommand.ExecuteNonQuery();
            }
        }

        transaction.Commit();
    }

    public IReadOnlyList<AppProfile> LoadProfiles()
    {
        using var connection = OpenConnection();
        using var profileCommand = connection.CreateCommand();
        profileCommand.CommandText = """
            SELECT id, name, publisher, category, description
            FROM profiles
            WHERE enabled = 1
            ORDER BY name;
            """;

        var profileRows = new List<(string Id, string Name, string Publisher, string Category, string Description)>();
        using (var reader = profileCommand.ExecuteReader())
        {
            while (reader.Read())
            {
                profileRows.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4)));
            }
        }

        var profiles = new List<AppProfile>();
        foreach (var row in profileRows)
        {
            profiles.Add(new AppProfile
            {
                Id = row.Id,
                Name = row.Name,
                Publisher = row.Publisher,
                Category = row.Category,
                Description = row.Description,
                Paths = LoadPathRules(connection, row.Id)
            });
        }

        return profiles;
    }

    public AppProfile? GetProfile(string profileId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, publisher, category, description
            FROM profiles
            WHERE id = $id
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$id", profileId);
        string id;
        string name;
        string publisher;
        string category;
        string description;
        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read())
            {
                return null;
            }

            id = reader.GetString(0);
            name = reader.GetString(1);
            publisher = reader.GetString(2);
            category = reader.GetString(3);
            description = reader.GetString(4);
        }

        return new AppProfile
        {
            Id = id,
            Name = name,
            Publisher = publisher,
            Category = category,
            Description = description,
            Paths = LoadPathRules(connection, profileId)
        };
    }

    public void InsertSnapshot(SnapshotRecord snapshot)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO snapshots(
                id, profile_id, profile_name, label, archive_path, created_at,
                size_bytes, file_count, status, is_safety, source_snapshot_id, notes
            )
            VALUES(
                $id, $profile_id, $profile_name, $label, $archive_path, $created_at,
                $size_bytes, $file_count, $status, $is_safety, $source_snapshot_id, $notes
            );
            """;
        AddSnapshotParameters(command, snapshot);
        command.ExecuteNonQuery();
    }

    public void DeleteSnapshot(string snapshotId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM snapshots WHERE id = $id;";
        command.Parameters.AddWithValue("$id", snapshotId);
        command.ExecuteNonQuery();
    }

    public void DeleteProfile(string profileId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM profiles WHERE id = $id;";
        command.Parameters.AddWithValue("$id", profileId);
        command.ExecuteNonQuery();
    }

    public SnapshotRecord? GetSnapshot(string snapshotId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = SnapshotSelect + " WHERE id = $id LIMIT 1;";
        command.Parameters.AddWithValue("$id", snapshotId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadSnapshot(reader) : null;
    }

    public IReadOnlyList<SnapshotRecord> LoadSnapshots(int limit = 200)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = SnapshotSelect + " ORDER BY created_at DESC LIMIT $limit;";
        command.Parameters.AddWithValue("$limit", limit);
        using var reader = command.ExecuteReader();
        var snapshots = new List<SnapshotRecord>();
        while (reader.Read())
        {
            snapshots.Add(ReadSnapshot(reader));
        }

        return snapshots;
    }

    public void InsertJob(JobRecord job)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO jobs(
                id, job_type, profile_id, snapshot_id, status, detail,
                started_at, finished_at, error_message
            )
            VALUES(
                $id, $job_type, $profile_id, $snapshot_id, $status, $detail,
                $started_at, $finished_at, $error_message
            );
            """;
        AddJobParameters(command, job);
        command.ExecuteNonQuery();
    }

    public void UpdateJob(JobRecord job)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE jobs SET
                status = $status,
                detail = $detail,
                finished_at = $finished_at,
                error_message = $error_message,
                snapshot_id = $snapshot_id
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", job.Id);
        command.Parameters.AddWithValue("$status", job.Status);
        command.Parameters.AddWithValue("$detail", job.Detail);
        command.Parameters.AddWithValue("$finished_at", (object?)job.FinishedAt?.ToString("O") ?? DBNull.Value);
        command.Parameters.AddWithValue("$error_message", (object?)job.ErrorMessage ?? DBNull.Value);
        command.Parameters.AddWithValue("$snapshot_id", (object?)job.SnapshotId ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<JobRecord> LoadJobs(int limit = 100)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, job_type, profile_id, snapshot_id, status, detail,
                   started_at, finished_at, error_message
            FROM jobs
            ORDER BY started_at DESC
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", limit);
        using var reader = command.ExecuteReader();
        var jobs = new List<JobRecord>();
        while (reader.Read())
        {
            jobs.Add(new JobRecord
            {
                Id = reader.GetString(0),
                JobType = reader.GetString(1),
                ProfileId = reader.GetString(2),
                SnapshotId = reader.IsDBNull(3) ? null : reader.GetString(3),
                Status = reader.GetString(4),
                Detail = reader.GetString(5),
                StartedAt = ParseDate(reader.GetString(6)),
                FinishedAt = reader.IsDBNull(7) ? null : ParseDate(reader.GetString(7)),
                ErrorMessage = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }

        return jobs;
    }

    public string? GetSetting(string key)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM settings WHERE key = $key LIMIT 1;";
        command.Parameters.AddWithValue("$key", key);
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : Convert.ToString(value);
    }

    public void SetSetting(string key, string value)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO settings(key, value)
            VALUES($key, $value)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;
            """;
        command.Parameters.AddWithValue("$key", key);
        command.Parameters.AddWithValue("$value", value);
        command.ExecuteNonQuery();
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return connection;
    }

    private static List<PathRule> LoadPathRules(SqliteConnection connection, string profileId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT label, configured_path, include_glob, exclude_glob
            FROM path_rules
            WHERE profile_id = $profile_id
            ORDER BY id;
            """;
        command.Parameters.AddWithValue("$profile_id", profileId);
        using var reader = command.ExecuteReader();
        var rules = new List<PathRule>();
        while (reader.Read())
        {
            rules.Add(new PathRule
            {
                Label = reader.GetString(0),
                Path = reader.GetString(1),
                IncludeGlob = reader.IsDBNull(2) ? null : reader.GetString(2),
                ExcludeGlob = reader.IsDBNull(3) ? null : reader.GetString(3)
            });
        }

        return rules;
    }

    private static void AddSnapshotParameters(SqliteCommand command, SnapshotRecord snapshot)
    {
        command.Parameters.AddWithValue("$id", snapshot.Id);
        command.Parameters.AddWithValue("$profile_id", snapshot.ProfileId);
        command.Parameters.AddWithValue("$profile_name", snapshot.ProfileName);
        command.Parameters.AddWithValue("$label", snapshot.Label);
        command.Parameters.AddWithValue("$archive_path", snapshot.ArchivePath);
        command.Parameters.AddWithValue("$created_at", snapshot.CreatedAt.ToString("O"));
        command.Parameters.AddWithValue("$size_bytes", snapshot.SizeBytes);
        command.Parameters.AddWithValue("$file_count", snapshot.FileCount);
        command.Parameters.AddWithValue("$status", snapshot.Status);
        command.Parameters.AddWithValue("$is_safety", snapshot.IsSafetySnapshot ? 1 : 0);
        command.Parameters.AddWithValue("$source_snapshot_id", (object?)snapshot.SourceSnapshotId ?? DBNull.Value);
        command.Parameters.AddWithValue("$notes", (object?)snapshot.Notes ?? DBNull.Value);
    }

    private static void AddJobParameters(SqliteCommand command, JobRecord job)
    {
        command.Parameters.AddWithValue("$id", job.Id);
        command.Parameters.AddWithValue("$job_type", job.JobType);
        command.Parameters.AddWithValue("$profile_id", job.ProfileId);
        command.Parameters.AddWithValue("$snapshot_id", (object?)job.SnapshotId ?? DBNull.Value);
        command.Parameters.AddWithValue("$status", job.Status);
        command.Parameters.AddWithValue("$detail", job.Detail);
        command.Parameters.AddWithValue("$started_at", job.StartedAt.ToString("O"));
        command.Parameters.AddWithValue("$finished_at", (object?)job.FinishedAt?.ToString("O") ?? DBNull.Value);
        command.Parameters.AddWithValue("$error_message", (object?)job.ErrorMessage ?? DBNull.Value);
    }

    private static SnapshotRecord ReadSnapshot(SqliteDataReader reader)
    {
        return new SnapshotRecord
        {
            Id = reader.GetString(0),
            ProfileId = reader.GetString(1),
            ProfileName = reader.GetString(2),
            Label = reader.GetString(3),
            ArchivePath = reader.GetString(4),
            CreatedAt = ParseDate(reader.GetString(5)),
            SizeBytes = reader.GetInt64(6),
            FileCount = reader.GetInt32(7),
            Status = reader.GetString(8),
            IsSafetySnapshot = reader.GetInt32(9) != 0,
            SourceSnapshotId = reader.IsDBNull(10) ? null : reader.GetString(10),
            Notes = reader.IsDBNull(11) ? null : reader.GetString(11)
        };
    }

    private static DateTimeOffset ParseDate(string value)
    {
        return DateTimeOffset.TryParse(value, null, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed)
            ? parsed
            : DateTimeOffset.UtcNow;
    }

    private const string SnapshotSelect = """
        SELECT id, profile_id, profile_name, label, archive_path, created_at,
               size_bytes, file_count, status, is_safety, source_snapshot_id, notes
        FROM snapshots
        """;
}
