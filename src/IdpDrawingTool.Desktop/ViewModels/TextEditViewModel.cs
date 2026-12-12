using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 문자 내용 수정 창(S-10, AC-97). TEXT는 한 줄(256자), MTEXT는 10,000자.
/// MTEXT는 서식 코드가 있으면 원문 그대로, 없으면 여러 줄로 보이고 저장할 때 <c>\P</c>로 바꾼다. 내용이 같으면 명령을 만들지 않는다.
/// </summary>
public sealed partial class TextEditViewModel : ObservableObject
{
    public const int MaxTextLength = 256;
    public const int MaxMTextLength = 10_000;

    private static readonly Regex FormatCodes = new(@"[{}]|\\[A-OQ-Za-z~]", RegexOptions.CultureInvariant);

    private readonly string _original;

    public TextEditViewModel(Entity entity)
    {
        Handle = entity.Handle;
        Layer = entity.Layer;
        switch (entity)
        {
            case MTextEntity m:
                IsMText = true;
                _original = m.RawText;
                HasFormatCodes = FormatCodes.IsMatch(m.RawText);
                _text = HasFormatCodes ? m.RawText : m.RawText.Replace("\\P", "\n", StringComparison.Ordinal);
                break;
            case TextEntity t:
                _original = t.Text;
                _text = t.Text;
                break;
            default:
                throw new ArgumentException("not a text entity", nameof(entity));
        }
    }

    public Handle Handle { get; }

    public string Layer { get; }

    public bool IsMText { get; }

    public bool HasFormatCodes { get; }

    /// <summary>여러 줄 텍스트 상자(서식 코드 없는 MTEXT).</summary>
    public bool IsMultiline => IsMText && !HasFormatCodes;

    public bool IsRawMode => IsMText && HasFormatCodes;

    public string Title => Strings.Get(IsRawMode ? "s10.titleRaw" : "s10.title");

    public string KindLine => Strings.Format("s10.kindLine", ("kind", Strings.Get(IsMText ? "s10.kindMText" : "s10.kindText")), ("layer", Layer));

    public string Note => Strings.Get("s10.note");

    public string FormattedWarning => Strings.Get("s10.formatted");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanOk))]
    private string _text;

    [ObservableProperty]
    private string? _error;

    public bool CanOk => !string.IsNullOrEmpty(Text);

    /// <summary>저장할 값: TEXT는 줄바꿈을 공백으로, 서식 없는 MTEXT는 줄바꿈을 <c>\P</c>로, 원문 모드는 그대로.</summary>
    public string Result
    {
        get
        {
            var t = Text;
            if (!IsMText)
            {
                return t.Replace("\r\n", " ", StringComparison.Ordinal).Replace('\n', ' ').Replace('\r', ' ');
            }

            return HasFormatCodes ? t : t.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\\P", StringComparison.Ordinal);
        }
    }

    public bool IsChanged => !string.Equals(Result, _original, StringComparison.Ordinal);

    /// <summary>확정 때 검증. 오류면 <see cref="Error"/>에 문구를 두고 false.</summary>
    public bool Validate()
    {
        var length = Result.Length;
        var max = IsMText ? MaxMTextLength : MaxTextLength;
        if (length == 0)
        {
            Error = Strings.Get("s10.errorEmpty");
            return false;
        }

        if (length > max)
        {
            Error = Strings.Get(IsMText ? "s10.errorLen10000" : "s10.errorLen256");
            return false;
        }

        Error = null;
        return true;
    }

    public bool Accepted { get; set; }
}
