using System.Globalization;
using Avalonia.Data.Converters;
using IdpDrawingTool.Desktop.ViewModels;

namespace IdpDrawingTool.Desktop.Controls;

/// <summary>
/// 가상화 목록 행의 문구를 부를 때 현재 언어로 만든다(architecture 5.10.2 "긴 목록"). 첫 입력은 행, 둘째 입력은
/// <see cref="Services.LanguageVersion"/>(언어가 바뀔 때마다 증가)이라 보이는 행만 다시 계산되고 행마다 구독하지 않는다.
/// </summary>
public sealed class RowTextConverter : IMultiValueConverter
{
    public static RowTextConverter Kind { get; } = new(RowText.Kind);

    public static RowTextConverter Object { get; } = new(RowText.Object);

    public static RowTextConverter Summary { get; } = new(RowText.Summary);

    private readonly RowText _which;

    private RowTextConverter(RowText which) => _which = which;

    private enum RowText { Kind, Object, Summary }

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
        values.Count == 0 ? string.Empty : (values[0], _which) switch
        {
            (DiffRow r, RowText.Kind) => r.KindText,
            (DiffRow r, RowText.Object) => r.ObjectText,
            (DiffRow r, RowText.Summary) => r.Summary,
            (LayerDiffRow r, RowText.Kind) => r.KindText,
            (LayerDiffRow r, RowText.Summary) => r.Summary,
            _ => string.Empty,
        };
}
