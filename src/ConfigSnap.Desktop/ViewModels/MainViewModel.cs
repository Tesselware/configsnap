using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using ConfigSnap.Core.Models;
using ConfigSnap.Core.Persistence;
using ConfigSnap.Core.Services;

namespace ConfigSnap.Desktop.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly AppCatalogService _catalogService;
    private readonly ConfigurationScanner _scanner;
    private readonly ConfigSnapDatabase _database;
    private readonly SnapshotManager _snapshotManager;
    private readonly string _catalogPath;
    private readonly List<AppProfileViewModel> _allProfiles = [];
    private bool _initialized;
    private string _currentPage = "Dashboard";
    private string _searchQuery = string.Empty;
    private bool _isBusy;
    private int _progressPercent;
    private string _statusMessage = "Готово к работе";
    private string _errorMessage = string.Empty;
    private string _lastScanText = "Еще не запускалась";
    private bool _isDarkTheme = true;
    private string _currentPageTitle = "Обзор";
    private string _currentPageSubtitle = "Состояние локальных конфигураций";
    private string _retentionCountText = "20";
    private bool _createSafetySnapshots = true;

    public MainViewModel(
        AppCatalogService catalogService,
        ConfigurationScanner scanner,
        ConfigSnapDatabase database,
        SnapshotManager snapshotManager,
        string catalogPath)
    {
        _catalogService = catalogService;
        _scanner = scanner;
        _database = database;
        _snapshotManager = snapshotManager;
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
        Snapshots = new ObservableCollection<SnapshotViewModel>();
        Jobs = new ObservableCollection<JobViewModel>();

        RunScanCommand = new AsyncRelayCommand(RunScanAsync, () => !IsBusy && Profiles.Count > 0);
        RequestCreateSnapshotCommand = new RelayCommand<AppProfileViewModel>(profile =>
        {
            if (profile is not null)
            {
                CreateSnapshotRequested?.Invoke(profile);
            }
        }, profile => profile is not null && !IsBusy);
        RequestRestoreSnapshotCommand = new RelayCommand<SnapshotViewModel>(snapshot =>
        {
            if (snapshot is not null)
            {
                RestoreSnapshotRequested?.Invoke(snapshot);
            }
        }, snapshot => snapshot is not null && !IsBusy);
        RequestDeleteSnapshotCommand = new RelayCommand<SnapshotViewModel>(snapshot =>
        {
            if (snapshot is not null)
            {
                DeleteSnapshotRequested?.Invoke(snapshot);
            }
        }, snapshot => snapshot is not null && !IsBusy);
        RequestAddProfileCommand = new RelayCommand(() => AddProfileRequested?.Invoke());
        RequestDeleteProfileCommand = new RelayCommand<AppProfileViewModel>(profile =>
        {
            if (profile is not null)
            {
                DeleteProfileRequested?.Invoke(profile);
            }
        }, profile => profile is not null && profile.IsCustom && !IsBusy);
        RequestExportSnapshotCommand = new RelayCommand<SnapshotViewModel>(snapshot =>
        {
            if (snapshot is not null)
            {
                ExportSnapshotRequested?.Invoke(snapshot);
            }
        }, snapshot => snapshot is not null && !IsBusy);
        NavigateToProgramsCommand = new RelayCommand(() => CurrentPage = "Programs");
        SaveSettingsCommand = new RelayCommand(SaveSettings);
    }

    public event Action<AppProfileViewModel>? CreateSnapshotRequested;
    public event Action<SnapshotViewModel>? RestoreSnapshotRequested;
    public event Action<SnapshotViewModel>? DeleteSnapshotRequested;
    public event Action? AddProfileRequested;
    public event Action<AppProfileViewModel>? DeleteProfileRequested;
    public event Action<SnapshotViewModel>? ExportSnapshotRequested;

    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; }
    public ObservableCollection<AppProfileViewModel> Profiles { get; }
    public ObservableCollection<AppProfileViewModel> FilteredProfiles { get; }
    public ObservableCollection<SnapshotViewModel> Snapshots { get; }
    public ObservableCollection<JobViewModel> Jobs { get; }
    public ICommand RunScanCommand { get; }
    public ICommand RequestCreateSnapshotCommand { get; }
    public ICommand RequestRestoreSnapshotCommand { get; }
    public ICommand RequestDeleteSnapshotCommand { get; }
    public ICommand RequestAddProfileCommand { get; }
    public ICommand RequestDeleteProfileCommand { get; }
    public ICommand RequestExportSnapshotCommand { get; }
    public ICommand NavigateToProgramsCommand { get; }
    public ICommand SaveSettingsCommand { get; }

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
            ((RelayCommand<AppProfileViewModel>)RequestCreateSnapshotCommand).RaiseCanExecuteChanged();
            ((RelayCommand<SnapshotViewModel>)RequestRestoreSnapshotCommand).RaiseCanExecuteChanged();
            ((RelayCommand<SnapshotViewModel>)RequestDeleteSnapshotCommand).RaiseCanExecuteChanged();
            ((RelayCommand<AppProfileViewModel>)RequestDeleteProfileCommand).RaiseCanExecuteChanged();
            ((RelayCommand<SnapshotViewModel>)RequestExportSnapshotCommand).RaiseCanExecuteChanged();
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

    public string StoragePath => _snapshotManager.StorageRoot;
    public string DatabasePath => _database.DatabasePath;
    public string ScanButtonText => IsBusy ? "Выполняем…" : "Проверить конфигурации";
    public bool HasJobs => Jobs.Count > 0;
    public bool HasNoJobs => Jobs.Count == 0;
    public bool HasSnapshots => Snapshots.Count > 0;
    public bool HasNoSnapshots => Snapshots.Count == 0;
    public AppProfileViewModel? FirstAvailableProfile => Profiles.FirstOrDefault(profile => profile.IsDetected) ?? Profiles.FirstOrDefault();

    public string RetentionCountText
    {
        get => _retentionCountText;
        set => SetProperty(ref _retentionCountText, value);
    }

    public bool CreateSafetySnapshots
    {
        get => _createSafetySnapshots;
        set => SetProperty(ref _createSafetySnapshots, value);
    }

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
            var catalogProfiles = await _catalogService.LoadAsync(_catalogPath);
            _database.UpsertProfiles(catalogProfiles);
            var profiles = _database.LoadProfiles();
            foreach (var profile in profiles)
            {
                var viewModel = new AppProfileViewModel(profile);
                _allProfiles.Add(viewModel);
                Profiles.Add(viewModel);
            }

            LoadPersistedSnapshots();
            LoadPersistedJobs();
            LoadSettings();
            UpdateFilter();
            RefreshSummary();
            RaiseCommandStates();
            StatusMessage = $"Готово, профилей: {Profiles.Count}";
        }
        catch (Exception exception)
        {
            SetError($"Не удалось открыть локальное хранилище. {exception.Message}");
        }
    }

    public async Task CreateSnapshotAsync(AppProfileViewModel profile, string label)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearError();
        var job = StartJob("snapshot", profile.Id, "Создание снимка", "Подготовка файлов");
        try
        {
            StatusMessage = $"Создаем снимок {profile.Name}…";
            var snapshot = await _snapshotManager.CreateSnapshotAsync(profile.Profile, label);
            Snapshots.Insert(0, new SnapshotViewModel(snapshot));
            OnPropertyChanged(nameof(HasSnapshots));
            OnPropertyChanged(nameof(HasNoSnapshots));
            job.SnapshotId = snapshot.Id;
            job.Status = "Готово";
            job.Detail = $"Сохранено файлов: {snapshot.FileCount:N0}";
            job.FinishedAt = DateTimeOffset.Now;
            _database.UpdateJob(job.ToRecord());
            StatusMessage = snapshot.Status == "Готово"
                ? $"Снимок «{snapshot.Label}» сохранен"
                : $"Снимок сохранен с предупреждениями";
            PruneSnapshots();
        }
        catch (OperationCanceledException)
        {
            CompleteJobWithError(job, "Операция отменена", null);
            StatusMessage = "Создание снимка отменено";
        }
        catch (Exception exception)
        {
            CompleteJobWithError(job, "Не удалось создать снимок", exception.Message);
            SetError($"Не удалось создать снимок. {exception.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    public Task<RestorePreview> PreviewRestoreAsync(SnapshotViewModel snapshot)
    {
        return _snapshotManager.PreviewRestoreAsync(snapshot.Snapshot);
    }

    public async Task RestoreSnapshotAsync(SnapshotViewModel snapshot, bool createSafetySnapshot)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearError();
        var job = StartJob("restore", snapshot.Snapshot.ProfileId, "Восстановление снимка", "Подготовка preview");
        try
        {
            StatusMessage = $"Восстанавливаем «{snapshot.Label}»…";
            var result = await _snapshotManager.RestoreAsync(snapshot.Snapshot, createSafetySnapshot);
            job.SnapshotId = snapshot.Id;
            job.Status = result.Warnings.Count == 0 ? "Готово" : "Готово с предупреждениями";
            job.Detail = $"Восстановлено: {result.RestoredCount}, пропущено: {result.SkippedCount}";
            job.FinishedAt = DateTimeOffset.Now;
            _database.UpdateJob(job.ToRecord());
            LoadPersistedSnapshots();
            StatusMessage = result.Warnings.Count == 0
                ? "Восстановление завершено"
                : "Восстановление завершено с предупреждениями";
        }
        catch (OperationCanceledException)
        {
            CompleteJobWithError(job, "Операция отменена", null);
            StatusMessage = "Восстановление отменено";
        }
        catch (Exception exception)
        {
            CompleteJobWithError(job, "Не удалось восстановить снимок", exception.Message);
            SetError($"Не удалось восстановить снимок. {exception.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task DeleteSnapshotAsync(SnapshotViewModel snapshot)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearError();
        try
        {
            await Task.Run(() => _snapshotManager.DeleteSnapshot(snapshot.Snapshot));
            var existing = Snapshots.FirstOrDefault(item => item.Id == snapshot.Id);
            if (existing is not null)
            {
                Snapshots.Remove(existing);
            }

            OnPropertyChanged(nameof(HasSnapshots));
            OnPropertyChanged(nameof(HasNoSnapshots));
            StatusMessage = "Снимок удален";
        }
        catch (Exception exception)
        {
            SetError($"Не удалось удалить снимок. {exception.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task ExportSnapshotAsync(SnapshotViewModel snapshot, string destinationPath)
    {
        try
        {
            await Task.Run(() => _snapshotManager.ExportSnapshot(snapshot.Snapshot, destinationPath));
            StatusMessage = "Снимок экспортирован";
            ClearError();
        }
        catch (Exception exception)
        {
            SetError($"Не удалось экспортировать снимок. {exception.Message}");
        }
    }

    public async Task DeleteProfileAsync(AppProfileViewModel profile)
    {
        if (!profile.IsCustom)
        {
            return;
        }

        try
        {
            await Task.Run(() => _database.DeleteProfile(profile.Id));
            _allProfiles.Remove(profile);
            Profiles.Remove(profile);
            UpdateFilter();
            RefreshSummary();
            StatusMessage = $"Профиль «{profile.Name}» удален";
            ClearError();
            RaiseCommandStates();
        }
        catch (Exception exception)
        {
            SetError($"Не удалось удалить профиль. {exception.Message}");
        }
    }

    public async Task AddProfileAsync(AppProfile profile)
    {
        if (Profiles.Any(existing => existing.Id == profile.Id))
        {
            return;
        }

        try
        {
            await Task.Run(() => _database.UpsertProfiles([profile]));
            var viewModel = new AppProfileViewModel(profile);
            _allProfiles.Add(viewModel);
            Profiles.Add(viewModel);
            UpdateFilter();
            RefreshSummary();
            StatusMessage = $"Профиль «{profile.Name}» добавлен";
            ClearError();
            RaiseCommandStates();
        }
        catch (Exception exception)
        {
            SetError($"Не удалось добавить профиль. {exception.Message}");
        }
    }

    private async Task RunScanAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearError();
        ProgressPercent = 0;
        var job = StartJob("scan", string.Empty, "Проверка конфигураций", "Подготовка профилей");
        try
        {
            for (var index = 0; index < Profiles.Count; index++)
            {
                var profile = Profiles[index];
                StatusMessage = $"Проверяем {profile.Name}…";
                job.Detail = $"{index + 1} из {Profiles.Count}: {profile.Name}";
                _database.UpdateJob(job.ToRecord());
                var result = await _scanner.ScanAsync(profile.Profile);
                profile.ApplyScan(result);
                ProgressPercent = (index + 1) * 100 / Profiles.Count;
                RefreshSummary();
            }

            LastScanText = DateTimeOffset.Now.ToString("dd.MM.yyyy, HH:mm");
            job.Status = "Готово";
            job.Detail = $"Проверено профилей: {Profiles.Count}";
            job.FinishedAt = DateTimeOffset.Now;
            _database.UpdateJob(job.ToRecord());
            StatusMessage = "Проверка завершена, файлы не изменялись";
        }
        catch (OperationCanceledException)
        {
            CompleteJobWithError(job, "Проверка отменена", null);
            StatusMessage = "Проверка отменена";
        }
        catch (Exception exception)
        {
            CompleteJobWithError(job, "Проверка завершилась с ошибкой", exception.Message);
            SetError($"Проверка завершилась с ошибкой. {exception.Message}");
        }
        finally
        {
            IsBusy = false;
            RefreshSummary();
        }
    }

    private JobViewModel StartJob(string jobType, string profileId, string title, string detail)
    {
        var job = new JobViewModel
        {
            JobType = jobType,
            ProfileId = profileId,
            Title = title,
            Status = "Выполняется",
            Detail = detail,
            StartedAt = DateTimeOffset.Now
        };
        Jobs.Insert(0, job);
        _database.InsertJob(job.ToRecord());
        OnPropertyChanged(nameof(HasJobs));
        OnPropertyChanged(nameof(HasNoJobs));
        return job;
    }

    private static void CompleteJobWithError(JobViewModel job, string detail, string? error)
    {
        job.Status = "Ошибка";
        job.Detail = detail;
        job.ErrorMessage = error;
        job.FinishedAt = DateTimeOffset.Now;
    }

    private void LoadPersistedSnapshots()
    {
        Snapshots.Clear();
        foreach (var snapshot in _database.LoadSnapshots())
        {
            Snapshots.Add(new SnapshotViewModel(snapshot));
        }

        OnPropertyChanged(nameof(HasSnapshots));
        OnPropertyChanged(nameof(HasNoSnapshots));
    }

    private void LoadPersistedJobs()
    {
        Jobs.Clear();
        foreach (var record in _database.LoadJobs())
        {
            var job = new JobViewModel(record);
            if (string.Equals(job.Status, "Выполняется", StringComparison.Ordinal))
            {
                job.Status = "Ошибка";
                job.Detail = "Операция прервана закрытием приложения";
                job.FinishedAt = DateTimeOffset.Now;
                _database.UpdateJob(job.ToRecord());
            }

            Jobs.Add(job);
        }

        OnPropertyChanged(nameof(HasJobs));
        OnPropertyChanged(nameof(HasNoJobs));
    }

    private void LoadSettings()
    {
        RetentionCountText = _database.GetSetting("retention_count") ?? "20";
        CreateSafetySnapshots = !string.Equals(
            _database.GetSetting("create_safety_snapshots"),
            "false",
            StringComparison.OrdinalIgnoreCase);
    }

    private void SaveSettings()
    {
        if (!int.TryParse(RetentionCountText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var retention)
            || retention is < 1 or > 200)
        {
            SetError("Количество хранимых снимков должно быть от 1 до 200.");
            return;
        }

        RetentionCountText = retention.ToString(CultureInfo.InvariantCulture);
        _database.SetSetting("retention_count", RetentionCountText);
        _database.SetSetting("create_safety_snapshots", CreateSafetySnapshots.ToString());
        PruneSnapshots();
        StatusMessage = "Настройки сохранены";
        ClearError();
    }

    private void PruneSnapshots()
    {
        if (!int.TryParse(RetentionCountText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var retention))
        {
            return;
        }

        var candidates = Snapshots
            .Where(snapshot => !snapshot.IsSafetySnapshot)
            .OrderByDescending(snapshot => snapshot.Snapshot.CreatedAt)
            .Skip(retention)
            .ToList();

        foreach (var snapshot in candidates)
        {
            try
            {
                _snapshotManager.DeleteSnapshot(snapshot.Snapshot);
                Snapshots.Remove(snapshot);
            }
            catch
            {
                // A failed cleanup stays visible in the history and can be retried later.
            }
        }

        OnPropertyChanged(nameof(HasSnapshots));
        OnPropertyChanged(nameof(HasNoSnapshots));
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
        OnPropertyChanged(nameof(FirstAvailableProfile));
    }

    private void RaiseCommandStates()
    {
        ((AsyncRelayCommand)RunScanCommand).RaiseCanExecuteChanged();
        ((RelayCommand<AppProfileViewModel>)RequestCreateSnapshotCommand).RaiseCanExecuteChanged();
        ((RelayCommand<SnapshotViewModel>)RequestRestoreSnapshotCommand).RaiseCanExecuteChanged();
        ((RelayCommand<SnapshotViewModel>)RequestDeleteSnapshotCommand).RaiseCanExecuteChanged();
        ((RelayCommand<AppProfileViewModel>)RequestDeleteProfileCommand).RaiseCanExecuteChanged();
        ((RelayCommand<SnapshotViewModel>)RequestExportSnapshotCommand).RaiseCanExecuteChanged();
    }

    private void SetError(string message)
    {
        ErrorMessage = message;
        OnPropertyChanged(nameof(HasError));
        StatusMessage = "Требуется действие";
    }

    private void ClearError()
    {
        ErrorMessage = string.Empty;
        OnPropertyChanged(nameof(HasError));
    }

    private static long ParseBytes(string text)
    {
        var normalized = text.Replace(',', '.');
        if (normalized.EndsWith("КБ", StringComparison.Ordinal))
        {
            return (long)(double.Parse(normalized[..^2].Trim(), CultureInfo.InvariantCulture) * 1024);
        }

        if (normalized.EndsWith("МБ", StringComparison.Ordinal))
        {
            return (long)(double.Parse(normalized[..^2].Trim(), CultureInfo.InvariantCulture) * 1024 * 1024);
        }

        if (normalized.EndsWith("ГБ", StringComparison.Ordinal))
        {
            return (long)(double.Parse(normalized[..^2].Trim(), CultureInfo.InvariantCulture) * 1024 * 1024 * 1024);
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
