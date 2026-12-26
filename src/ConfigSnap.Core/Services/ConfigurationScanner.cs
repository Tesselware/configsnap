using ConfigSnap.Core.Models;

namespace ConfigSnap.Core.Services;

public sealed class ConfigurationScanner
{
    private const int MaxFilesPerPath = 1_500;
    private const long MaxBytesPerPath = 200 * 1024 * 1024;

    public Task<AppScanResult> ScanAsync(AppProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return Task.Run(() => Scan(profile, cancellationToken), cancellationToken);
    }

    private static AppScanResult Scan(AppProfile profile, CancellationToken cancellationToken)
    {
        var pathResults = new List<PathScanResult>();
        foreach (var rule in profile.Paths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            pathResults.Add(ScanPath(rule, cancellationToken));
        }

        var status = pathResults.Any(result => result.Status == ScanStatus.Error)
            ? ScanStatus.Error
            : pathResults.Any(result => result.Status == ScanStatus.Found)
                ? ScanStatus.Found
                : ScanStatus.Missing;

        return new AppScanResult
        {
            AppId = profile.Id,
            Status = status,
            Paths = pathResults,
            CompletedAt = DateTimeOffset.UtcNow
        };
    }

    private static PathScanResult ScanPath(PathRule rule, CancellationToken cancellationToken)
    {
        var resolvedPath = PathResolver.Resolve(rule.Path);
        if (string.IsNullOrWhiteSpace(resolvedPath) || !Directory.Exists(resolvedPath))
        {
            return new PathScanResult
            {
                Label = rule.Label,
                ConfiguredPath = rule.Path,
                ResolvedPath = resolvedPath,
                Status = ScanStatus.Missing
            };
        }

        var fileCount = 0;
        long sizeBytes = 0;
        var isTruncated = false;

        try
        {
            foreach (var file in Directory.EnumerateFiles(resolvedPath, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();
                fileCount++;
                try
                {
                    sizeBytes += new FileInfo(file).Length;
                }
                catch (UnauthorizedAccessException)
                {
                    // The file remains part of the read-only scan, but its size is unavailable.
                }
                catch (IOException)
                {
                    // A file can disappear during a scan. Keep the rest of the result usable.
                }

                if (fileCount >= MaxFilesPerPath || sizeBytes >= MaxBytesPerPath)
                {
                    isTruncated = true;
                    break;
                }
            }
        }
        catch (UnauthorizedAccessException exception)
        {
            return new PathScanResult
            {
                Label = rule.Label,
                ConfiguredPath = rule.Path,
                ResolvedPath = resolvedPath,
                Status = ScanStatus.Error,
                FileCount = fileCount,
                SizeBytes = sizeBytes,
                IsTruncated = isTruncated,
                ErrorMessage = $"Нет доступа к папке: {exception.Message}"
            };
        }
        catch (IOException exception)
        {
            return new PathScanResult
            {
                Label = rule.Label,
                ConfiguredPath = rule.Path,
                ResolvedPath = resolvedPath,
                Status = ScanStatus.Error,
                FileCount = fileCount,
                SizeBytes = sizeBytes,
                IsTruncated = isTruncated,
                ErrorMessage = $"Не удалось прочитать папку: {exception.Message}"
            };
        }

        return new PathScanResult
        {
            Label = rule.Label,
            ConfiguredPath = rule.Path,
            ResolvedPath = resolvedPath,
            Status = ScanStatus.Found,
            FileCount = fileCount,
            SizeBytes = sizeBytes,
            IsTruncated = isTruncated
        };
    }
}
