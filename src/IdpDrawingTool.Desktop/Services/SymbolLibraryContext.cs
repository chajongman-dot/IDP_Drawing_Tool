using IdpDrawingTool.Core.Settings;
using IdpDrawingTool.Core.Symbols;

namespace IdpDrawingTool.Desktop.Services;

/// <summary>
/// 심볼 창(S-14)·만들기 창·작업 도면 창이 함께 쓰는 라이브러리 접점: 저장소, 대화상자, 현재 설정, 내장 심볼 표시 이름(두 언어).
/// 만들기·이름 바꾸기·삭제는 모두 이 저장소를 거치고 도면 실행 취소와 무관하다(AC-316·AC-319).
/// </summary>
public sealed class SymbolLibraryContext(ISymbolLibraryStore store, IDialogService dialogs, Func<AppSettings> settings)
{
    public ISymbolLibraryStore Store => store;

    public IDialogService Dialogs => dialogs;

    public AppSettings Settings => settings();

    /// <summary>작업 도면이 주 창과 같이 쓰는 그리기 방식 기억.</summary>
    public ViewModels.DrawModeMemory DrawModes { get; init; } = ViewModels.DrawModeMemory.Shared;

    /// <summary>작업 도면이 주 창과 같이 쓰는 직교·스냅 설정. 주 창 밖에서 만들면 설정값으로 새로 만든다.</summary>
    public ViewModels.DraftingSettings Drafting { get => _drafting ??= new ViewModels.DraftingSettings(Settings); init => _drafting = value; }

    private ViewModels.DraftingSettings? _drafting;

    /// <summary>내장 심볼 표시 이름(한국어·영어 둘 다). 내 심볼 이름이 이와 같으면 거부한다(AC-313).</summary>
    public static IReadOnlyList<string> BuiltinNames()
    {
        var names = new List<string>();
        foreach (var d in BuiltinSymbols.All)
        {
            if (d.NameKey is { } key)
            {
                foreach (var map in new[] { StringTable.Korean().Map, StringTable.English().Map })
                {
                    if (map.TryGetValue(key, out var v))
                    {
                        names.Add(v);
                    }
                }
            }
        }

        return names;
    }

    /// <summary>저장소 오류를 사용자 문구 키로 바꾼다(AC-320).</summary>
    public static string ErrorKey(LibraryError error) => error switch
    {
        LibraryError.NewerVersion => "err.symbolLib.newer",
        LibraryError.Duplicate => "err.symbolName.Duplicate",
        LibraryError.InvalidName => "err.symbolName.InvalidChar",
        LibraryError.TooMany => "err.symbolLib.tooMany",
        LibraryError.NotFound => "err.symbolLib.notFound",
        LibraryError.Locked => "err.symbolLib.locked",
        _ => "err.symbolLib.saveFailed",
    };

    public static string NameErrorKey(NameError error) => "err.symbolName." + error;
}
