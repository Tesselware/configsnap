using ConfigSnap.Core.Models;

namespace ConfigSnap.Desktop.ViewModels;

public sealed class NavigationItemViewModel
{
    public string Key { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string Glyph { get; init; } = string.Empty;
}

public sealed class JobViewModel : ObservableObject
{
    private string _status;
    private string _detail;
    private DateTimeOffset? _finishedAt;
    private string? _errorMessage;

    public JobViewModel()
    {
        Id = Guid.NewGuid().ToString("N");
        StartedAt = DateTimeOffset.Now;
        _status = "Готово";
        _detail = string.Empty;
    }

    public JobViewModel(JobRecord record)
    {
        Id = record.Id;
        JobType = record.JobType;
        ProfileId = record.ProfileId;
        SnapshotId = record.SnapshotId;
        Title = record.JobType switch
        {
            "snapshot" => "Создание снимка",
            "restore" => "Восстановление снимка",
            "scan" => "Проверка конфигураций",
            _ => record.JobType
        };
        StartedAt = record.StartedAt;
        _status = record.Status;
        _detail = record.Detail;
        _finishedAt = record.FinishedAt;
        _errorMessage = record.ErrorMessage;
    }

    public string Id { get; init; }
    public string JobType { get; init; } = string.Empty;
    public string ProfileId { get; init; } = string.Empty;
    public string? SnapshotId { get; set; }
    public string Title { get; init; } = string.Empty;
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

    public DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset? FinishedAt
    {
        get => _finishedAt;
        set => SetProperty(ref _finishedAt, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public string StartedText => StartedAt.ToLocalTime().ToString("dd.MM.yyyy, HH:mm");
    public string StatusKind => Status switch
    {
        "Готово" => "success",
        "Ошибка" => "error",
        "Выполняется" => "progress",
        _ => "neutral"
    };

    public JobRecord ToRecord()
    {
        return new JobRecord
        {
            Id = Id,
            JobType = JobType,
            ProfileId = ProfileId,
            SnapshotId = SnapshotId,
            Status = Status,
            Detail = Detail,
            StartedAt = StartedAt,
            FinishedAt = FinishedAt,
            ErrorMessage = ErrorMessage
        };
    }
}
