using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Symbols;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 새로 그려서 만들기 작업 도면(F-44, AC-317, architecture 5.14.6): 파일 없는 메모리 도면을 새 <see cref="DrawingViewModel"/>으로 감싸
/// 별도 창에 띄운다. 기존 그리기·편집 도구(선·원·호·문자·이동·복사·회전·삭제·실행 취소)를 같은 명령으로 쓰고, 원래 도면과 상태를 공유하지 않는다.
/// "심볼로 저장"은 작업 도면의 모든 객체로 <see cref="SymbolFromSelection"/>을 적용해 내 라이브러리에 저장한다.
/// </summary>
public sealed partial class SymbolWorkViewModel : ViewModelBase
{
    private readonly SymbolLibraryContext _library;

    public SymbolWorkViewModel(SymbolLibraryContext library)
    {
        _library = library;
        var model = new DrawingModel(
            new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
            [new Layer("0", CadColor.FromAci(7), "Continuous", true, false, false, new Handle(0x10))],
            [],
            textStyles: [new TextStyle("Standard", null, null, "Arial", 1, 0)])
        {
            CurrentTextStyleName = "Standard",
        };
        var document = new DrawingDocument(model, new SourceInfo("(작업 도면)", DwgVersion.AC1032, DateTime.UtcNow), new EditSession(model));
        Drawing = new DrawingViewModel(
            document, new LoadReport(DwgVersion.AC1032, new Dictionary<string, int>(), [], 0, [], null), library.Settings, drafting: library.Drafting)
        { AllowSymbols = false, DrawModes = library.DrawModes };
        library.Drafting.Changed += OnDraftingChanged;
        Drawing.Edit.TextInputRequested += (_, _) => _ = RunTextInputAsync();
        Drawing.Session.Stack.Changed += (_, _) => NotifyState();
        Drawing.Session.Selection.Changed += (_, _) => NotifyState();
        Drawing.Edit.Changed += (_, _) => NotifyState();
        Drawing.StatusRequested += (_, t) => Status = t.ToString();
    }

    public DrawingViewModel Drawing { get; }

    /// <summary>창이 닫힐 때 공유 설정 구독을 푼다.</summary>
    public void Detach() => _library.Drafting.Changed -= OnDraftingChanged;

    private void OnDraftingChanged(object? sender, EventArgs e) => Drawing.OnDraftingChanged();

    /// <summary>저장에 성공한 심볼의 Id(저장하지 않고 닫으면 null).</summary>
    public string? SavedId { get; private set; }

    /// <summary>저장 성공 뒤 창을 닫으라는 요청.</summary>
    public event EventHandler? CloseRequested;

    [ObservableProperty]
    private string? _status;

    public string Title => Strings.Get("dlg.drawSymbol.title");

    public bool HasContent => Drawing.Model.ModelSpace.Count > 0;

    public bool CanSave => HasContent && (!Drawing.Edit.IsActive || Drawing.Edit.IsAwaitingFirstPoint || Drawing.Edit.IsModifyIdle);

    public bool CanUndo => Drawing.CanUndo;

    public bool CanRedo => Drawing.CanRedo;

    public bool CanDelete => Drawing.Session.Selection.Count > 0;

    private void NotifyState()
    {
        OnPropertyChanged(nameof(HasContent));
        OnPropertyChanged(nameof(CanSave));
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        OnPropertyChanged(nameof(CanDelete));
        OnPropertyChanged(nameof(IsLineActive));
        OnPropertyChanged(nameof(IsPolylineActive));
        OnPropertyChanged(nameof(IsRectangleActive));
        OnPropertyChanged(nameof(IsCircleActive));
        OnPropertyChanged(nameof(IsArcActive));
        OnPropertyChanged(nameof(IsTextActive));
        OnPropertyChanged(nameof(IsMoveActive));
        OnPropertyChanged(nameof(IsCopyActive));
        OnPropertyChanged(nameof(IsRotateActive));
        OnPropertyChanged(nameof(IsMirrorActive));
        OnPropertyChanged(nameof(IsOffsetActive));
        OnPropertyChanged(nameof(IsTrimActive));
        OnPropertyChanged(nameof(IsExtendActive));
    }

    public bool IsLineActive => Drawing.Edit.Tool == EditTool.Line;

    public bool IsPolylineActive => Drawing.Edit.Tool == EditTool.Polyline;

    public bool IsRectangleActive => Drawing.Edit.Tool == EditTool.Rectangle;

    public bool IsCircleActive => Drawing.Edit.Tool == EditTool.Circle;

    public bool IsArcActive => Drawing.Edit.Tool == EditTool.Arc;

    public bool IsTextActive => Drawing.Edit.Tool == EditTool.Text;

    public bool IsMoveActive => Drawing.Edit.Tool == EditTool.Move;

    public bool IsCopyActive => Drawing.Edit.Tool == EditTool.Copy;

    public bool IsRotateActive => Drawing.Edit.Tool == EditTool.Rotate;

    public bool IsOffsetActive => Drawing.Edit.Tool == EditTool.Offset;

    public bool IsTrimActive => Drawing.Edit.Tool == EditTool.Trim;

    public bool IsExtendActive => Drawing.Edit.Tool == EditTool.Extend;

    public bool IsMirrorActive => Drawing.Edit.Tool == EditTool.Mirror;

    [RelayCommand]
    private void StartEdit(string? tool)
    {
        if (Enum.TryParse<EditTool>(tool, out var t) && t != EditTool.Symbol && t != EditTool.ChangeLayer)
        {
            _ = Drawing.Edit.Start(t);
        }
    }

    [RelayCommand]
    private void Undo() => Drawing.Undo();

    [RelayCommand]
    private void Redo() => Drawing.Redo();

    [RelayCommand]
    private void DeleteSelected() => Drawing.DeleteSelection();

    /// <summary>점 입력 상자 확정(Enter).</summary>
    public bool SubmitInput(string? text) => Drawing.Edit.SubmitText(text);

    private async Task RunTextInputAsync()
    {
        if (Drawing.Edit.Stage != EditStage.TextDialog)
        {
            return;
        }

        var model = Drawing.Edit.CreateTextDialogModel();
        var accepted = await _library.Dialogs.ShowAddTextAsync(model);
        if (Drawing.Edit.Stage != EditStage.TextDialog)
        {
            return;
        }

        if (accepted && model.Draft is { } draft)
        {
            _ = Drawing.Edit.ConfirmTextDraft(draft);
        }
        else
        {
            Drawing.Edit.Cancel();
        }
    }

    /// <summary>
    /// "심볼로 저장": 이름·기준점(기본 경계 상자 중심)을 받아 라이브러리에 저장한다. 성공하면 <see cref="SavedId"/>를 정하고 닫기를 요청한다.
    /// 그린 객체가 없으면 안내만 한다(AC-311).
    /// </summary>
    [RelayCommand]
    public async Task SaveAsSymbolAsync()
    {
        Drawing.Edit.Cancel();
        var handles = Drawing.Model.ModelSpace.Select(e => e.Handle).ToList();
        if (handles.Count == 0)
        {
            Status = Strings.Get("err.symbolEmpty");
            return;
        }

        if (handles.Count > SymbolFromSelection.MaxShapes)
        {
            Status = Strings.Get("err.SymbolTooLarge");
            return;
        }

        var load = _library.Store.Load();
        var names = load.Symbols.Select(d => d.UserName ?? string.Empty).ToList();
        string? savedId = null;
        var model = new CreateSymbolViewModel(
            CreateSymbolMode.FromDrawing, string.Empty, SymbolFromSelection.DefaultBase(Drawing.Model, handles), 0, names, SymbolLibraryContext.BuiltinNames(),
            (name, basePoint, _) =>
            {
                var built = SymbolFromSelection.Build(Drawing.Model, handles, basePoint, name);
                if (built.Definition is not { } def)
                {
                    return built.Error == ErrorCode.SymbolTooLarge ? "err.SymbolTooLarge" : built.Error == ErrorCode.SymbolInvalidShape ? "err.symbolShape" : "err.symbolEmpty";
                }

                var result = _library.Store.Add(UserSymbolCodec.ToRecord(def, DateTime.UtcNow));
                if (!result.Ok)
                {
                    return SymbolLibraryContext.ErrorKey(result.Error);
                }

                savedId = def.Id;
                return null;
            });
        if (await _library.Dialogs.ShowCreateSymbolAsync(model) && model.Accepted && savedId is not null)
        {
            SavedId = savedId;
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>닫기·취소: 그린 내용이 있고 저장하지 않았으면 "저장하지 않고 닫을까요?" 확인(AC-317). 닫아도 되면 true.</summary>
    public async Task<bool> ConfirmCloseAsync()
    {
        if (SavedId is not null || !HasContent)
        {
            return true;
        }

        var answer = await _library.Dialogs.ShowMessageAsync(new MessageDialogModel(
            Strings.Get("dlg.drawSymbol.discard.title"), MessageIcon.Warning, [Strings.Get("dlg.drawSymbol.discard")],
            [
                new DialogButton("discard", Strings.Get("dlg.drawSymbol.discard.ok"), AutomationId: "S14.Work.Discard.Confirm"),
                new DialogButton("keep", Strings.Get("dlg.drawSymbol.discard.keep"), true, true, "S14.Work.Discard.Keep"),
            ],
            "S14.Work.Discard"));
        return answer == "discard";
    }

    protected override void OnLanguageChangedCore() => OnPropertyChanged(nameof(Title));
}
