using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Symbols;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

public enum CreateSymbolMode { FromSelection, FromDrawing, Rename }

/// <summary>
/// 내 심볼 만들기·이름 바꾸기·"심볼로 저장" 입력 창(S-14 하위, F-44, AC-310·AC-313·AC-314·AC-319).
/// [확인]은 검증을 통과하면 <c>commit</c>(라이브러리 저장 등)을 부르고, 저장이 실패하면 창을 닫지 않고 입력을 유지한 채 안내한다(AC-320).
/// </summary>
public sealed partial class CreateSymbolViewModel : ViewModelBase
{
    private readonly IReadOnlyList<string> _existingNames;
    private readonly IReadOnlyList<string> _builtinNames;
    private readonly Func<string, Point2, bool, string?> _commit;
    private string? _nameKey;
    private string? _baseKey;
    private string? _saveKey;

    /// <param name="commit">이름·기준점·원본 교체 여부를 받아 처리하고, 실패하면 문구 키를, 성공하면 null을 돌려준다.</param>
    public CreateSymbolViewModel(
        CreateSymbolMode mode, string initialName, Point2 initialBase, int excluded,
        IReadOnlyList<string> existingUserNames, IReadOnlyList<string> builtinNames, Func<string, Point2, bool, string?> commit)
    {
        Mode = mode;
        Excluded = excluded;
        _existingNames = existingUserNames;
        _builtinNames = builtinNames;
        _commit = commit;
        _nameText = initialName;
        _baseText = string.Format(CultureInfo.InvariantCulture, "{0:0.######}, {1:0.######}", initialBase.X, initialBase.Y);
        Refresh(showEmpty: false);
    }

    public CreateSymbolMode Mode { get; }

    public int Excluded { get; }

    public bool Accepted { get; private set; }

    /// <summary>확정한 이름(앞뒤 공백 제거)·기준점·원본 교체 여부.</summary>
    public string ResultName { get; private set; } = string.Empty;

    public Point2 ResultBase { get; private set; }

    public bool ResultReplace { get; private set; }

    public string Title => Strings.Get(Mode switch
    {
        CreateSymbolMode.FromSelection => "dlg.createSymbol.title",
        CreateSymbolMode.FromDrawing => "dlg.saveSymbol.title",
        _ => "dlg.renameSymbol.title",
    });

    public bool ShowBase => Mode != CreateSymbolMode.Rename;

    public bool ShowReplace => Mode == CreateSymbolMode.FromSelection;

    public bool HasExcludedNote => Excluded > 0;

    public string ExcludedNote => Strings.Format("dlg.createSymbol.excluded", ("n", Strings.Count(Excluded)));

    [ObservableProperty]
    private string _nameText;

    partial void OnNameTextChanged(string value)
    {
        _saveKey = null;
        Refresh(showEmpty: false);
    }

    [ObservableProperty]
    private string _baseText;

    partial void OnBaseTextChanged(string value)
    {
        _saveKey = null;
        Refresh(showEmpty: false);
    }

    [ObservableProperty]
    private bool _replaceOriginal;

    public string? NameMessage => _nameKey is null ? null : Strings.Get(_nameKey);

    public string? BaseMessage => _baseKey is null ? null : Strings.Get(_baseKey);

    public string? SaveMessage => _saveKey is null ? null : Strings.Get(_saveKey);

    public bool HasError => _nameKey is not null || _baseKey is not null;

    private void Refresh(bool showEmpty)
    {
        var err = SymbolNameRules.Validate(NameText, _existingNames, _builtinNames);
        _nameKey = err is null || (err == NameError.Empty && !showEmpty) ? null : SymbolLibraryContext.NameErrorKey(err.Value);
        _baseKey = ShowBase ? PointParser.Parse(BaseText, null).ErrorKey : null;
        OnPropertyChanged(nameof(NameMessage));
        OnPropertyChanged(nameof(BaseMessage));
        OnPropertyChanged(nameof(SaveMessage));
        OnPropertyChanged(nameof(HasError));
    }

    /// <summary>[확인]. 이름·기준점 검증 → 저장(commit). 실패하면 입력을 유지하고 false.</summary>
    public bool TryConfirm()
    {
        Refresh(showEmpty: true);
        if (HasError || (SymbolNameRules.Validate(NameText, _existingNames, _builtinNames) is not null))
        {
            return false;
        }

        var point = ShowBase && PointParser.Parse(BaseText, null).Point is { } p ? p : new Point2(0, 0);
        var name = SymbolNameRules.Normalize(NameText);
        var replace = ShowReplace && ReplaceOriginal;
        _saveKey = _commit(name, point, replace);
        OnPropertyChanged(nameof(SaveMessage));
        if (_saveKey is not null)
        {
            return false;
        }

        ResultName = name;
        ResultBase = point;
        ResultReplace = replace;
        Accepted = true;
        return true;
    }

    protected override void OnLanguageChangedCore()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(ExcludedNote));
        Refresh(showEmpty: false);
    }
}
