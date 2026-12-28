using ConfigSnap.Core.Models;

namespace ConfigSnap.Desktop.ViewModels;

public sealed class SnapshotViewModel : ObservableObject
{
    public SnapshotViewModel(SnapshotRecord snapshot)
    {
        Snapshot = snapshot;
    }

    public SnapshotRecord Snapshot { get; }
    public string Id => Snapshot.Id;
    public string ProfileName => Snapshot.ProfileName;
    public string Label => Snapshot.Label;
    public string CreatedText => Snapshot.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy, HH:mm");
    public string SizeText => FormatBytes(Snapshot.SizeBytes);
    public string FilesText => $"{Snapshot.FileCount:N0} файлов";
    public string Status => Snapshot.Status;
    public bool IsSafetySnapshot => Snapshot.IsSafetySnapshot;
    public string SafetyText => IsSafetySnapshot ? "Safety snapshot" : "Снимок";
    public string Notes => Snapshot.Notes ?? string.Empty;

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
