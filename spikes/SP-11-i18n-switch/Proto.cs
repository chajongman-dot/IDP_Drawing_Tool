using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.Tests;

public partial class ProtoWindow : Window
{
    public ProtoWindow() => AvaloniaXamlLoader.Load(this);
}

/// <summary>architecture 5.10.2 "긴 목록" 방식 시제품: 언어가 바뀔 때마다 1 증가하는 정수.</summary>
public sealed class LangVersion : INotifyPropertyChanged
{
    public static LangVersion Instance { get; } = new();

    private int _version;

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Version
    {
        get => _version;
        private set
        {
            _version = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Version)));
        }
    }

    public void Bump() => Version++;
}

public sealed class ProtoConv : IMultiValueConverter
{
    public static ProtoConv Instance { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
        values.Count > 0 && values[0] is string kind ? Strings.Get("diff.kind." + kind) : string.Empty;
}

public sealed class ProtoRow(int no, string kind)
{
    public int No { get; } = no;

    public string Kind { get; } = kind;

    /// <summary>제품 DiffRow 와 같은 방식: 만들 때 문구를 쥔다.</summary>
    public string StoredText { get; } = Strings.Get("diff.kind." + kind);
}

public sealed record ProtoChoice(string Label);

public sealed class ProtoVm
{
    public ProtoVm(int n)
    {
        string[] kinds = ["Deleted", "Added", "Changed", "Unchanged"];
        Rows = new ObservableCollection<ProtoRow>(Enumerable.Range(1, n).Select(i => new ProtoRow(i, kinds[i % 4])));
        Choices = [new ProtoChoice(Strings.Get("menu.file")), new ProtoChoice(Strings.Get("menu.edit"))];
    }

    public ObservableCollection<ProtoRow> Rows { get; }

    public List<ProtoChoice> Choices { get; }
}
