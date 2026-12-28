using ConfigSnap.Core.Models;

namespace ConfigSnap.Desktop.ViewModels;

public sealed class AppProfileViewModel : ObservableObject
{
    private string _statusText = "Не проверено";
    private string _statusKind = "neutral";
    private int _fileCount;
    private string _sizeText = "Нет данных";
    private string _pathSummary = "Путь будет проверен при сканировании";
    private string _lastScanText = "Еще не проверялась";
    private bool _isDetected;
    private string? _errorMessage;
    private bool _isTruncated;

    public AppProfileViewModel(AppProfile profile)
    {
        Profile = profile;
    }

    public AppProfile Profile { get; }
    public string Id => Profile.Id;
    public string Name => Profile.Name;
    public string Publisher => Profile.Publisher;
    public string Category => Profile.Category;
    public string Description => Profile.Description;
    public bool IsCustom => Profile.Id.StartsWith("custom-", StringComparison.OrdinalIgnoreCase);
    public string Initials => string.Concat(Profile.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => part[0])).ToUpperInvariant();
    public string ConfiguredPaths => string.Join("\n", Profile.Paths.Select(path => path.Path));

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string StatusKind
    {
        get => _statusKind;
        private set => SetProperty(ref _statusKind, value);
    }

    public int FileCount
    {
        get => _fileCount;
        private set => SetProperty(ref _fileCount, value);
    }

    public string SizeText
    {
        get => _sizeText;
        private set => SetProperty(ref _sizeText, value);
    }

    public string PathSummary
    {
        get => _pathSummary;
        private set => SetProperty(ref _pathSummary, value);
    }

    public string LastScanText
    {
        get => _lastScanText;
        private set => SetProperty(ref _lastScanText, value);
    }

    public bool IsDetected
    {
        get => _isDetected;
        private set => SetProperty(ref _isDetected, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public bool IsTruncated
    {
        get => _isTruncated;
        private set => SetProperty(ref _isTruncated, value);
    }

    public void ApplyScan(AppScanResult result)
    {
        FileCount = result.FileCount;
        SizeText = FormatBytes(result.SizeBytes);
        IsDetected = result.Status == ScanStatus.Found;
        IsTruncated = result.IsTruncated;
        ErrorMessage = result.Paths.FirstOrDefault(path => path.ErrorMessage is not null)?.ErrorMessage;
        PathSummary = result.Paths.FirstOrDefault(path => path.Status == ScanStatus.Found)?.ResolvedPath
            ?? result.Paths.FirstOrDefault()?.ResolvedPath
            ?? "Путь не найден";
        LastScanText = result.CompletedAt.ToLocalTime().ToString("dd.MM.yyyy, HH:mm");
        StatusText = result.Status switch
        {
            ScanStatus.Found => result.IsTruncated ? "Найдено, есть лимит" : "Найдено",
            ScanStatus.Missing => "Папка не найдена",
            ScanStatus.Error => "Нужна проверка",
            _ => "Не проверено"
        };
        StatusKind = result.Status switch
        {
            ScanStatus.Found => "success",
            ScanStatus.Missing => "warning",
            ScanStatus.Error => "error",
            _ => "neutral"
        };
        OnPropertyChanged(nameof(ConfiguredPaths));
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} Б";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024d:0.#} КБ";
        }

        if (bytes < 1024 * 1024 * 1024)
        {
            return $"{bytes / (1024d * 1024d):0.#} МБ";
        }

        return $"{bytes / (1024d * 1024d * 1024d):0.##} ГБ";
    }
}
