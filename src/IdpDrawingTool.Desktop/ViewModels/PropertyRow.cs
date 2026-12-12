namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>속성 패널·측정 결과의 2열 행(이름 muted / 값).</summary>
public sealed record PropertyRow(
    string Name, string Value, bool IsSection = false, bool IsMono = false, bool IsItalic = false,
    string? ValueAutomationId = null, string? Tooltip = null);
