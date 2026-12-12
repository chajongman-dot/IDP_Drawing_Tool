using CommunityToolkit.Mvvm.ComponentModel;

namespace IdpDrawingTool.Desktop.ViewModels;

public enum NoticeKind { Info, Warning }

/// <summary>알림 띠 한 줄(S-3 c). 4px 왼쪽 막대 + 아이콘 + 문구 + 동작 링크 + 닫기.</summary>
public sealed class NoticeViewModel(NoticeKind kind, string text, string automationId, string? actionText = null, Action? action = null)
{
    public NoticeKind Kind { get; } = kind;

    public string Text { get; } = text;

    public string? ActionText { get; } = actionText;

    public string AutomationId { get; } = automationId;

    public string ActionAutomationId => AutomationId + ".Details";

    public string CloseAutomationId => AutomationId + ".Close";

    public bool HasAction => ActionText is not null;

    public bool IsWarning => Kind == NoticeKind.Warning;

    public string Icon => Services.Strings.Get(IsWarning ? "icon.warning" : "icon.info");

    public Action? Action { get; } = action;

    public Action<NoticeViewModel>? OnClose { get; set; }

    public void Invoke() => Action?.Invoke();

    public void Close() => OnClose?.Invoke(this);
}

public sealed partial class RecentItemViewModel(string path, DateTimeOffset openedAt) : ObservableObject
{
    public string Path { get; } = path;

    public string FileName => System.IO.Path.GetFileName(Path);

    public string Folder => System.IO.Path.GetDirectoryName(Path) ?? string.Empty;

    public string Detail => Folder + "  ·  " + openedAt.ToString("MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
}
