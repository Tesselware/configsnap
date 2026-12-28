using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ConfigSnap.Core.Models;
using ConfigSnap.Core.Persistence;

namespace ConfigSnap.Core.Services;

public sealed class SnapshotManager
{
    private const int MaxFilesPerPath = 1_500;
    private const long MaxBytesPerPath = 200 * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly ConfigSnapDatabase _database;

    public SnapshotManager(ConfigSnapDatabase database, string storageRoot)
    {
        _database = database;
        StorageRoot = Path.GetFullPath(storageRoot);
    }

    public string StorageRoot { get; }

    public Task<SnapshotRecord> CreateSnapshotAsync(
        AppProfile profile,
        string label,
        bool isSafetySnapshot = false,
        string? sourceSnapshotId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return Task.Run(
            () => CreateSnapshot(profile, label, isSafetySnapshot, sourceSnapshotId, cancellationToken),
            cancellationToken);
    }

    public Task<RestorePreview> PreviewRestoreAsync(SnapshotRecord snapshot, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return Task.Run(() => PreviewRestore(snapshot, cancellationToken), cancellationToken);
    }

    public Task<RestoreResult> RestoreAsync(
        SnapshotRecord snapshot,
        bool createSafetySnapshot = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return Task.Run(
            () => Restore(snapshot, createSafetySnapshot, cancellationToken),
            cancellationToken);
    }

    public void DeleteSnapshot(SnapshotRecord snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        EnsureArchiveInsideStorage(snapshot.ArchivePath);
        if (File.Exists(snapshot.ArchivePath))
        {
            File.Delete(snapshot.ArchivePath);
        }

        _database.DeleteSnapshot(snapshot.Id);
    }

    public void ExportSnapshot(SnapshotRecord snapshot, string destinationPath)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        EnsureArchiveInsideStorage(snapshot.ArchivePath);
        var destination = Path.GetFullPath(destinationPath);
        var destinationDirectory = Path.GetDirectoryName(destination);
        if (!string.IsNullOrWhiteSpace(destinationDirectory))
        {
            Directory.CreateDirectory(destinationDirectory);
        }

        File.Copy(snapshot.ArchivePath, destination, overwrite: false);
    }

    private SnapshotRecord CreateSnapshot(
        AppProfile profile,
        string label,
        bool isSafetySnapshot,
        string? sourceSnapshotId,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(StorageRoot);
        var archiveDirectory = Path.Combine(StorageRoot, "snapshots");
        var workingDirectory = Path.Combine(StorageRoot, "working");
        Directory.CreateDirectory(archiveDirectory);
        Directory.CreateDirectory(workingDirectory);

        var snapshotId = Guid.NewGuid().ToString("N");
        var stagingDirectory = Path.Combine(workingDirectory, snapshotId);
        var archivePath = Path.Combine(archiveDirectory, $"{snapshotId}.zip");
        var warnings = new List<string>();
        var manifest = new SnapshotManifest
        {
            SnapshotId = snapshotId,
            ProfileId = profile.Id,
            ProfileName = profile.Name,
            CreatedAt = DateTimeOffset.UtcNow
        };
        var fileCount = 0;

        try
        {
            Directory.CreateDirectory(stagingDirectory);

            for (var index = 0; index < profile.Paths.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var rule = profile.Paths[index];
                var resolvedPath = PathResolver.Resolve(rule.Path);
                EnsureSourceOutsideStorage(resolvedPath);

                var archiveRoot = $"paths/{index + 1:D2}-{SanitizeSegment(rule.Label)}";
                manifest.Paths.Add(new ManifestPath
                {
                    Label = rule.Label,
                    ConfiguredPath = rule.Path,
                    ResolvedPath = resolvedPath,
                    ArchiveRoot = archiveRoot
                });

                if (string.IsNullOrWhiteSpace(resolvedPath) || !Directory.Exists(resolvedPath))
                {
                    warnings.Add($"{rule.Label}: папка не найдена");
                    continue;
                }

                var pathBytes = 0L;
                var pathFiles = 0;
                try
                {
                    foreach (var sourceFile in Directory.EnumerateFiles(resolvedPath, "*", SearchOption.AllDirectories))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if (IsReparsePoint(sourceFile))
                        {
                            warnings.Add($"{rule.Label}: пропущена ссылка {sourceFile}");
                            continue;
                        }

                        if (pathFiles >= MaxFilesPerPath || pathBytes >= MaxBytesPerPath)
                        {
                            warnings.Add($"{rule.Label}: достигнут лимит файлов или размера");
                            break;
                        }

                        var relativePath = Path.GetRelativePath(resolvedPath, sourceFile);
                        var manifestArchivePath = CombineArchivePath(archiveRoot, relativePath);
                        var stagedPath = Path.Combine(stagingDirectory, manifestArchivePath.Replace('/', Path.DirectorySeparatorChar));
                        var sourceInfo = new FileInfo(sourceFile);
                        if (sourceInfo.Length + pathBytes > MaxBytesPerPath)
                        {
                            warnings.Add($"{rule.Label}: файл пропущен из-за лимита размера");
                            break;
                        }

                        Directory.CreateDirectory(Path.GetDirectoryName(stagedPath)!);
                        var hash = CopyAndHash(sourceFile, stagedPath, cancellationToken);
                        manifest.Files.Add(new ManifestFile
                        {
                            SourcePath = Path.GetFullPath(sourceFile),
                            ArchivePath = manifestArchivePath,
                            RelativePath = relativePath,
                            SizeBytes = sourceInfo.Length,
                            Sha256 = hash
                        });
                        pathBytes += sourceInfo.Length;
                        pathFiles++;
                        fileCount++;
                    }
                }
                catch (UnauthorizedAccessException exception)
                {
                    warnings.Add($"{rule.Label}: нет доступа, {exception.Message}");
                }
                catch (IOException exception)
                {
                    warnings.Add($"{rule.Label}: ошибка чтения, {exception.Message}");
                }
            }

            var manifestPath = Path.Combine(stagingDirectory, "manifest.json");
            File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, JsonOptions), Encoding.UTF8);
            ZipFile.CreateFromDirectory(stagingDirectory, archivePath, CompressionLevel.Fastest, includeBaseDirectory: false);

            var snapshot = new SnapshotRecord
            {
                Id = snapshotId,
                ProfileId = profile.Id,
                ProfileName = profile.Name,
                Label = string.IsNullOrWhiteSpace(label) ? $"Снимок {DateTime.Now:dd.MM.yyyy HH:mm}" : label.Trim(),
                ArchivePath = archivePath,
                CreatedAt = manifest.CreatedAt,
                SizeBytes = new FileInfo(archivePath).Length,
                FileCount = fileCount,
                Status = warnings.Count == 0 ? "Готово" : "Готово с предупреждениями",
                IsSafetySnapshot = isSafetySnapshot,
                SourceSnapshotId = sourceSnapshotId,
                Notes = warnings.Count == 0 ? null : string.Join(Environment.NewLine, warnings)
            };
            _database.InsertSnapshot(snapshot);
            return snapshot;
        }
        finally
        {
            if (Directory.Exists(stagingDirectory))
            {
                Directory.Delete(stagingDirectory, recursive: true);
            }
        }
    }

    private RestorePreview PreviewRestore(SnapshotRecord snapshot, CancellationToken cancellationToken)
    {
        EnsureArchiveInsideStorage(snapshot.ArchivePath);
        if (!File.Exists(snapshot.ArchivePath))
        {
            throw new FileNotFoundException("Архив снимка не найден.", snapshot.ArchivePath);
        }

        using var archive = ZipFile.OpenRead(snapshot.ArchivePath);
        var manifest = ReadManifest(archive);
        var changes = new List<RestoreChange>();
        foreach (var file in manifest.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var targetPath = Path.GetFullPath(file.SourcePath);
            RestoreChangeKind kind;
            string? detail = null;
            if (!IsSafeRestoreTarget(targetPath))
            {
                kind = RestoreChangeKind.Conflict;
                detail = "Путь не проходит проверку безопасности.";
            }
            else if (!File.Exists(targetPath))
            {
                kind = RestoreChangeKind.Create;
            }
            else
            {
                try
                {
                    var currentHash = ComputeHash(targetPath, cancellationToken);
                    kind = string.Equals(currentHash, file.Sha256, StringComparison.OrdinalIgnoreCase)
                        ? RestoreChangeKind.Unchanged
                        : RestoreChangeKind.Overwrite;
                }
                catch (UnauthorizedAccessException exception)
                {
                    kind = RestoreChangeKind.Conflict;
                    detail = $"Нет доступа: {exception.Message}";
                }
                catch (IOException exception)
                {
                    kind = RestoreChangeKind.Conflict;
                    detail = $"Ошибка чтения: {exception.Message}";
                }
            }

            changes.Add(new RestoreChange
            {
                TargetPath = targetPath,
                ArchivePath = file.ArchivePath,
                Kind = kind,
                SizeBytes = file.SizeBytes,
                Detail = detail
            });
        }

        return new RestorePreview
        {
            SnapshotId = snapshot.Id,
            ProfileName = snapshot.ProfileName,
            Changes = changes
        };
    }

    private RestoreResult Restore(
        SnapshotRecord snapshot,
        bool createSafetySnapshot,
        CancellationToken cancellationToken)
    {
        var preview = PreviewRestore(snapshot, cancellationToken);
        if (preview.HasBlockingConflicts)
        {
            throw new InvalidOperationException("Восстановление остановлено. В preview есть конфликтующие пути.");
        }

        string? safetySnapshotId = null;
        if (createSafetySnapshot)
        {
            var profile = _database.GetProfile(snapshot.ProfileId)
                ?? throw new InvalidOperationException("Профиль снимка не найден в локальной базе.");
            var safetySnapshot = CreateSnapshot(
                profile,
                $"Safety перед восстановлением: {snapshot.Label}",
                isSafetySnapshot: true,
                sourceSnapshotId: snapshot.Id,
                cancellationToken);
            safetySnapshotId = safetySnapshot.Id;
        }

        using var archive = ZipFile.OpenRead(snapshot.ArchivePath);
        var manifest = ReadManifest(archive);
        var temporaryDirectory = Path.Combine(StorageRoot, "working", $"restore-{Guid.NewGuid():N}");
        Directory.CreateDirectory(temporaryDirectory);
        var warnings = new List<string>();
        var restoredCount = 0;
        var skippedCount = 0;

        try
        {
            foreach (var change in preview.Changes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (change.Kind == RestoreChangeKind.Unchanged)
                {
                    skippedCount++;
                    continue;
                }

                var manifestFile = manifest.Files.First(file => file.ArchivePath == change.ArchivePath);
                var entry = archive.GetEntry(manifestFile.ArchivePath)
                    ?? throw new InvalidDataException($"В архиве отсутствует {manifestFile.ArchivePath}.");
                var extractedPath = Path.Combine(temporaryDirectory, manifestFile.ArchivePath.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(extractedPath)!);
                entry.ExtractToFile(extractedPath, overwrite: true);

                var targetDirectory = Path.GetDirectoryName(change.TargetPath);
                if (string.IsNullOrWhiteSpace(targetDirectory))
                {
                    warnings.Add($"Пропущен путь без папки: {change.TargetPath}");
                    skippedCount++;
                    continue;
                }

                Directory.CreateDirectory(targetDirectory);
                var targetTemporaryPath = Path.Combine(targetDirectory, $".configsnap-{Guid.NewGuid():N}.tmp");
                File.Copy(extractedPath, targetTemporaryPath, overwrite: true);
                try
                {
                    ReplaceFileAtomically(targetTemporaryPath, change.TargetPath);
                    restoredCount++;
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    if (File.Exists(targetTemporaryPath))
                    {
                        File.Delete(targetTemporaryPath);
                    }

                    warnings.Add($"{change.TargetPath}: {exception.Message}");
                    skippedCount++;
                }
            }
        }
        finally
        {
            if (Directory.Exists(temporaryDirectory))
            {
                Directory.Delete(temporaryDirectory, recursive: true);
            }
        }

        return new RestoreResult
        {
            SnapshotId = snapshot.Id,
            SafetySnapshotId = safetySnapshotId,
            RestoredCount = restoredCount,
            SkippedCount = skippedCount,
            CompletedAt = DateTimeOffset.UtcNow,
            Warnings = warnings
        };
    }

    private SnapshotManifest ReadManifest(ZipArchive archive)
    {
        var entry = archive.GetEntry("manifest.json")
            ?? throw new InvalidDataException("Снимок не содержит manifest.json.");
        using var stream = entry.Open();
        var manifest = JsonSerializer.Deserialize<SnapshotManifest>(stream, JsonOptions)
            ?? throw new InvalidDataException("Manifest снимка пуст.");
        if (manifest.SchemaVersion != 1)
        {
            throw new InvalidDataException($"Неподдерживаемая версия manifest: {manifest.SchemaVersion}.");
        }

        return manifest;
    }

    private void EnsureSourceOutsideStorage(string resolvedPath)
    {
        if (!string.IsNullOrWhiteSpace(resolvedPath) && IsUnderRoot(resolvedPath, StorageRoot))
        {
            throw new InvalidOperationException("Источник конфигурации находится внутри хранилища ConfigSnap.");
        }
    }

    private void EnsureArchiveInsideStorage(string archivePath)
    {
        var fullPath = Path.GetFullPath(archivePath);
        if (!IsUnderRoot(fullPath, StorageRoot))
        {
            throw new InvalidOperationException("Архив находится за пределами хранилища ConfigSnap.");
        }
    }

    private bool IsSafeRestoreTarget(string targetPath)
    {
        return Path.IsPathFullyQualified(targetPath)
            && !IsUnderRoot(targetPath, StorageRoot)
            && !string.Equals(targetPath, StorageRoot, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsUnderRoot(string path, string root)
    {
        var relative = Path.GetRelativePath(root, path);
        return relative == "." || (relative != ".." && !relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
    }

    private static bool IsReparsePoint(string path)
    {
        return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
    }

    private static string CombineArchivePath(string root, string relativePath)
    {
        var normalized = relativePath.Replace('\\', '/').TrimStart('/');
        return $"{root}/{normalized}";
    }

    private static string SanitizeSegment(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var builder = new StringBuilder();
        foreach (var character in value)
        {
            builder.Append(invalid.Contains(character) ? '_' : character);
        }

        var result = builder.ToString().Trim();
        return string.IsNullOrWhiteSpace(result) ? "path" : result;
    }

    private static string CopyAndHash(string sourcePath, string destinationPath, CancellationToken cancellationToken)
    {
        using var source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, FileOptions.SequentialScan);
        using var destination = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[64 * 1024];
        int read;
        while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            destination.Write(buffer, 0, read);
            hash.AppendData(buffer, 0, read);
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static string ComputeHash(string filePath, CancellationToken cancellationToken)
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 64 * 1024, FileOptions.SequentialScan);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[64 * 1024];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            hash.AppendData(buffer, 0, read);
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static void ReplaceFileAtomically(string temporaryPath, string targetPath)
    {
        if (File.Exists(targetPath))
        {
            try
            {
                File.Replace(temporaryPath, targetPath, null, ignoreMetadataErrors: true);
                return;
            }
            catch (PlatformNotSupportedException)
            {
                // Fall back to a same-directory overwrite on platforms without File.Replace.
            }
            catch (IOException)
            {
                // A locked target can still be replaced by Move on Windows in some cases.
            }
        }

        File.Move(temporaryPath, targetPath, overwrite: true);
    }
}
