namespace ConfigSnap.Desktop.ViewModels;

public sealed class NavigationItemViewModel
{
    public string Key { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string Glyph { get; init; } = string.Empty;
}

public sealed class JobViewModel : ObservableObject
{
    private string _status = "Готово";
    private string _detail = string.Empty;
    private DateTimeOffset _startedAt;
    private DateTimeOffset? _finishedAt;

    public string Title { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string Status
    {
        get => _status;
        set
        {
            if (SetProperty(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusKind));
            }
        }
    }

    public string Detail
    {
        get => _detail;
        set => SetProperty(ref _detail, value);
    }

    public DateTimeOffset StartedAt
    {
        get => _startedAt;
        init => _startedAt = value;
    }

    public DateTimeOffset? FinishedAt
    {
        get => _finishedAt;
        set => SetProperty(ref _finishedAt, value);
    }

    public string StartedText => StartedAt.ToLocalTime().ToString("dd.MM.yyyy, HH:mm");
    public string StatusKind => Status switch
    {
        "Готово" => "success",
        "Ошибка" => "error",
        "Выполняется" => "progress",
        _ => "neutral"
    };
}
