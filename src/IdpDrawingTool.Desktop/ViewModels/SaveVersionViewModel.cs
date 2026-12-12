using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

public enum SaveVersionAction { Cancel, Overwrite, SaveAs }

public sealed record SaveVersionItem(DwgVersion Version, string Label, string Code, bool IsDefault, string AutomationId);

/// <summary>
/// 저장 형식 선택 창(S-7 b). 목록은 쓰기 가능한 형식(AC1021 이상)만 새 형식이 위로 보이고 AC1015·AC1018은 항목 자체가 없다(AC-78, AC-107).
/// b-1은 Ctrl+S(덮어쓰기·다른 이름 선택), b-2는 다른 이름으로 저장(경로 선택 뒤).
/// </summary>
public sealed partial class SaveVersionViewModel : ObservableObject
{
    public SaveVersionViewModel(DwgVersion original, string fileName, bool isOverwriteVariant, bool showBackupNote, IReadOnlyList<DwgVersion> writable, DwgVersion defaultVersion)
    {
        FileName = fileName;
        IsOverwriteVariant = isOverwriteVariant;
        var list = writable.Where(SaveVersionPolicy.IsWritable).Distinct().OrderByDescending(v => (int)v).ToList();
        Items = [.. list.Select(v => new SaveVersionItem(v, Strings.Get("save.version." + v), v.Code(), v == defaultVersion, "S7.SaveVersion.Item." + v.Code()))];
        _selected = list.Contains(defaultVersion) ? defaultVersion : list.FirstOrDefault();
        OriginalFormat = Strings.Format("save.originalFormat", ("version", Strings.Get("version." + original)), ("fileName", fileName));
        BackupNote = isOverwriteVariant
            ? (showBackupNote ? Strings.Format("save.overwriteBackupNote", ("fileName", fileName)) : null)
            : Strings.Get("save.originalUntouchedNote");
    }

    public string FileName { get; }

    public bool IsOverwriteVariant { get; }

    public IReadOnlyList<SaveVersionItem> Items { get; }

    public string Notice => Strings.Get("save.versionUpgradeNotice");

    public string OriginalFormat { get; }

    public string LegacyNote => Strings.Get("save.legacyNote");

    public string? BackupNote { get; }

    public string DefaultNote => Strings.Get("save.version.defaultNote");

    [ObservableProperty]
    private DwgVersion _selected;

    public SaveVersionAction Action { get; set; } = SaveVersionAction.Cancel;
}
