using System.IO;
using System.Collections.ObjectModel;
using System.Windows.Input;
using ConfigSnap.Core.Models;
using ConfigSnap.Core.Services;

namespace ConfigSnap.Desktop.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly AppCatalogService _catalogService;
    private readonly ConfigurationScanner _scanner;
    private readonly string _catalogPath;
    private readonly List<AppProfileViewModel> _allProfiles = [];
    private bool _initialized;
    private string _currentPage = "Dashboard";
    private string _searchQuery = string.Empty;
    private bool _isBusy;
    private int _progressPercent;
    private string _statusMessage = "Готово к проверке";
    private string _errorMessage = string.Empty;
    private string _lastScanText = "Еще не запускалась";
    private bool _isDarkTheme = true;
    private string _currentPageTitle = "Обзор";
    private string _currentPageSubtitle = "Состояние локальных конфигураций";
    private JobViewModel? _activeJob;

    public MainViewModel(AppCatalogService catalogService, ConfigurationScanner scanner, string catalogPath)
    {
        _catalogService = catalogService;
        _scanner = scanner;
        _catalogPath = catalogPath;

        NavigationItems = new ObservableCollection<NavigationItemViewModel>
        {
            new() { Key = "Dashboard", Label = "Обзор", Glyph = "\uE80F" },
            new() { Key = "Programs", Label = "Программы", Glyph = "\uE71D" },
            new() { Key = "Snapshots", Label = "Снимки", Glyph = "\uE81C" },
            new() { Key = "Jobs", Label = "Задачи", Glyph = "\uE9D9" },
            new() { Key = "Settings", Label = "Настройки", Glyph = "\uE713" }
        };
        Profiles = new ObservableCollection<AppProfileViewModel>();
        FilteredProfiles = new ObservableCollection<AppProfileViewModel>();
        Jobs = new ObservableCollection<JobViewModel>();
        RunScanCommand = new AsyncRelayCommand(RunScanAsync, () => !IsBusy && Profiles.Count > 0);
        NavigateToProgramsCommand = new RelayCommand(() => CurrentPage = "Programs");
    }

    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; }
    public ObservableCollection<AppProfileViewModel> Profiles { get; }
    public ObservableCollection<AppProfileViewModel> FilteredProfiles { get; }
    public ObservableCollection<JobViewModel> Jobs { get; }
    public ICommand RunScanCommand { get; }
    public ICommand NavigateToProgramsCommand { get; }

    public string CurrentPage
    {
        get => _currentPage;
        set
        {
            if (!SetProperty(ref _currentPage, value))
            {
                return;
            }

            var page = NavigationItems.FirstOrDefault(item => item.Key == value);
            CurrentPageTitle = page?.Label ?? "Обзор";
            CurrentPageSubtitle = value switch
            {
                "Programs" => "Профили и найденные пути",
                "Snapshots" => "История резервных копий",
                "Jobs" => "Фоновые операции и результаты",
                "Settings" => "Локальные параметры ConfigSnap",
                _ => "Состояние локальных конфигураций"
            };
        }
    }

    public string CurrentPageTitle
    {
        get => _currentPageTitle;
        private set => SetProperty(ref _currentPageTitle, value);
    }

    public string CurrentPageSubtitle
    {
        get => _currentPageSubtitle;
        private set => SetProperty(ref _currentPageSubtitle, value);
    }

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (SetProperty(ref _searchQuery, value))
            {
                UpdateFilter();
            }
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (!SetProperty(ref _isBusy, value))
            {
                return;
            }

            OnPropertyChanged(nameof(IsNotBusy));
            OnPropertyChanged(nameof(ScanButtonText));
            ((AsyncRelayCommand)RunScanCommand).RaiseCanExecuteChanged();
        }
    }

    public bool IsNotBusy => !IsBusy;

    public int ProgressPercent
    {
        get => _progressPercent;
        private set => SetProperty(ref _progressPercent, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public string LastScanText
    {
        get => _lastScanText;
        private set => SetProperty(ref _lastScanText, value);
    }

    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set
        {
            if (SetProperty(ref _isDarkTheme, value))
            {
                ThemeManager.Apply(value ? ThemeMode.Dark : ThemeMode.Light);
            }
        }
    }

    public string StoragePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tesselware", "ConfigSnap");
    public string ScanButtonText => IsBusy ? "Проверяем…" : "Проверить конфигурации";
    public bool HasJobs => Jobs.Count > 0;
    public bool HasNoJobs => Jobs.Count == 0;
    public string DetectedProfilesText => $"{Profiles.Count(profile => profile.IsDetected)} из {Profiles.Count} профилей найдено";
    public string DetectedProfilesCount => Profiles.Count(profile => profile.IsDetected).ToString();
    public string TotalFilesText => Profiles.Sum(profile => profile.FileCount).ToString("N0");
    public string TotalSizeText => FormatBytes(Profiles.Sum(profile => ParseBytes(profile.SizeText)));
    public string AttentionMessage
    {
        get
        {
            var missing = Profiles.Count(profile => profile.StatusKind is "warning" or "error");
            return missing switch
            {
                0 => "После проверки здесь появятся пути, которые требуют внимания.",
                1 => "1 профиль требует проверки пути или доступа.",
                < 5 => $"{missing} профиля требуют проверки пути или доступа.",
                _ => $"{missing} профилей требуют проверки пути или доступа."
            };
        }
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        try
        {
            var profiles = await _catalogService.LoadAsync(_catalogPath);
            foreach (var profile in profiles)
            {
                var viewModel = new AppProfileViewModel(profile);
                _allProfiles.Add(viewModel);
                Profiles.Add(viewModel);
            }

            UpdateFilter();
            RefreshSummary();
            ((AsyncRelayCommand)RunScanCommand).RaiseCanExecuteChanged();
            StatusMessage = $"Каталог готов, профилей: {Profiles.Count}";
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Не удалось загрузить каталог программ. {exception.Message}";
            OnPropertyChanged(nameof(HasError));
        }
    }

    private async Task RunScanAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        OnPropertyChanged(nameof(HasError));
        ProgressPercent = 0;
        StatusMessage = "Подготовка проверки только для чтения…";
        var startedAt = DateTimeOffset.Now;
        _activeJob = new JobViewModel
        {
            Title = "Проверка конфигураций",
            Type = "Read-only scan",
            StartedAt = startedAt,
            Status = "Выполняется",
            Detail = "Подготовка профилей"
        };
        Jobs.Insert(0, _activeJob);
        OnPropertyChanged(nameof(HasJobs));
        OnPropertyChanged(nameof(HasNoJobs));

        try
        {
            for (var index = 0; index < Profiles.Count; index++)
            {
                var profile = Profiles[index];
                StatusMessage = $"Проверяем {profile.Name}…";
                _activeJob.Detail = $"{index + 1} из {Profiles.Count}: {profile.Name}";
                var result = await _scanner.ScanAsync(profile.Profile);
                profile.ApplyScan(result);
                ProgressPercent = (index + 1) * 100 / Profiles.Count;
                RefreshSummary();
            }

            LastScanText = startedAt.ToString("dd.MM.yyyy, HH:mm");
            _activeJob.Status = "Готово";
            _activeJob.Detail = $"Проверено профилей: {Profiles.Count}";
            _activeJob.FinishedAt = DateTimeOffset.Now;
            StatusMessage = "Проверка завершена, файлы не изменялись";
        }
        catch (OperationCanceledException)
        {
            _activeJob.Status = "Ошибка";
            _activeJob.Detail = "Проверка отменена";
            _activeJob.FinishedAt = DateTimeOffset.Now;
            StatusMessage = "Проверка отменена";
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Проверка завершилась с ошибкой. {exception.Message}";
            OnPropertyChanged(nameof(HasError));
            _activeJob.Status = "Ошибка";
            _activeJob.Detail = "Откройте подробности ошибки и повторите проверку";
            _activeJob.FinishedAt = DateTimeOffset.Now;
            StatusMessage = "Есть ошибка проверки";
        }
        finally
        {
            IsBusy = false;
            RefreshSummary();
        }
    }

    private void UpdateFilter()
    {
        var query = SearchQuery.Trim();
        var filtered = string.IsNullOrWhiteSpace(query)
            ? _allProfiles
            : _allProfiles.Where(profile => profile.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || profile.Category.Contains(query, StringComparison.OrdinalIgnoreCase)
                || profile.Description.Contains(query, StringComparison.OrdinalIgnoreCase));

        FilteredProfiles.Clear();
        foreach (var profile in filtered)
        {
            FilteredProfiles.Add(profile);
        }
    }

    private void RefreshSummary()
    {
        OnPropertyChanged(nameof(DetectedProfilesText));
        OnPropertyChanged(nameof(DetectedProfilesCount));
        OnPropertyChanged(nameof(TotalFilesText));
        OnPropertyChanged(nameof(TotalSizeText));
        OnPropertyChanged(nameof(AttentionMessage));
    }

    private static long ParseBytes(string text)
    {
        var normalized = text.Replace(',', '.');
        if (normalized.EndsWith("КБ", StringComparison.Ordinal))
        {
            return (long)(double.Parse(normalized[..^2].Trim(), System.Globalization.CultureInfo.InvariantCulture) * 1024);
        }

        if (normalized.EndsWith("МБ", StringComparison.Ordinal))
        {
            return (long)(double.Parse(normalized[..^2].Trim(), System.Globalization.CultureInfo.InvariantCulture) * 1024 * 1024);
        }

        if (normalized.EndsWith("ГБ", StringComparison.Ordinal))
        {
            return (long)(double.Parse(normalized[..^2].Trim(), System.Globalization.CultureInfo.InvariantCulture) * 1024 * 1024 * 1024);
        }

        return long.TryParse(normalized.Split(' ')[0], out var bytes) ? bytes : 0;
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
