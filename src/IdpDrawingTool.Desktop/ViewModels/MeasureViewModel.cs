using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

public enum MeasureMode { None, Distance, Angle, AngleByLines, Area }

/// <summary>측정 도구 상태와 결과(AC-39~AC-41). 계산은 Core <see cref="Measure"/>, 여기는 단계 진행과 표시 문자열만 맡는다. 도면은 바꾸지 않는다.</summary>
public sealed partial class MeasureViewModel : ViewModelBase
{
    private readonly DrawingModel _model;
    private readonly List<Point2> _points = [];
    private readonly List<LineEntity> _lines = [];

    public MeasureViewModel(DrawingModel model)
    {
        _model = model;
    }

    public event EventHandler? Changed;

    public ObservableCollection<PropertyRow> Results { get; } = [];

    [ObservableProperty]
    private MeasureMode _mode;

    [ObservableProperty]
    private string? _errorKey;

    public bool IsActive => Mode != MeasureMode.None;

    public bool HasResults => Results.Count > 0;

    /// <summary>캔버스에 남겨 그릴 측정선(cad-preview 점선).</summary>
    public IReadOnlyList<Point2> Points => _points;

    public bool NeedsPoint => Mode is MeasureMode.Distance or MeasureMode.Angle;

    /// <summary>직전 측정점(직교 기준, AC-437). 첫 점 전이거나 점을 받지 않으면 없다.</summary>
    public Point2? LastPoint => NeedsPoint && _points.Count > 0 ? _points[^1] : null;

    /// <summary>안내줄 문구 키(ui-guide 11.3 prompt.*).</summary>
    public string PromptKey => ErrorKey ?? Mode switch
    {
        MeasureMode.Distance => _points.Count == 0 ? "prompt.measureDistance1" : "prompt.measureDistance2",
        MeasureMode.Angle => _points.Count switch { 0 => "prompt.measureAngle1", 1 => "prompt.measureAngle2", _ => "prompt.measureAngle3" },
        MeasureMode.AngleByLines => _lines.Count == 0 ? "prompt.measureAngleLines1" : "prompt.measureAngleLines2",
        MeasureMode.Area => "prompt.measureArea",
        _ => "prompt.idle",
    };

    public void Start(MeasureMode mode)
    {
        Reset();
        Mode = mode;
        Notify();
    }

    /// <summary>Esc 또는 다른 명령: 측정 상태와 결과를 지운다.</summary>
    public void Cancel()
    {
        Reset();
        Notify();
    }

    public void AddPoint(Point2 p)
    {
        if (!NeedsPoint)
        {
            return;
        }

        ErrorKey = null;
        _points.Add(p);
        if (Mode == MeasureMode.Distance && _points.Count == 2)
        {
            var d = Measure.Distance(_points[0], _points[1]);
            SetResults(
                (Strings.Get("measure.distance"), Format(d.Distance)), (Strings.Get("measure.dx"), Format(d.Dx)), (Strings.Get("measure.dy"), Format(d.Dy)));
            Finish();
        }
        else if (Mode == MeasureMode.Angle && _points.Count == 3)
        {
            if (Measure.AngleDegrees(_points[0], _points[1], _points[2]) is { } deg)
            {
                SetResults((Strings.Get("measure.angle"), Format(deg) + "°"));
                Finish();
            }
            else
            {
                ErrorKey = "prompt.error.undefinedAngle";
                _points.RemoveAt(2);
            }
        }

        Notify();
    }

    /// <summary>면적 모드에서 객체를 골랐을 때, 또는 두 선 각도 모드에서 선을 골랐을 때.</summary>
    public void PickEntity(Entity? entity)
    {
        if (entity is null)
        {
            return;
        }

        ErrorKey = null;
        if (Mode == MeasureMode.Area)
        {
            var area = Measure.Area(entity);
            if (!area.IsClosed)
            {
                ErrorKey = "prompt.error.notClosed";
            }
            else
            {
                SetResults((Strings.Get("measure.area"), Format(area.Area)), (Strings.Get("measure.perimeter"), Format(area.Perimeter)));
                Finish();
            }
        }
        else if (Mode == MeasureMode.AngleByLines && entity is LineEntity line)
        {
            _lines.Add(line);
            _points.AddRange([line.Start, line.End]);
            if (_lines.Count == 2)
            {
                if (Measure.AngleDegrees(_lines[0], _lines[1]) is { } deg)
                {
                    SetResults((Strings.Get("measure.angle"), Format(deg) + "°"));
                    Finish();
                }
                else
                {
                    ErrorKey = "prompt.error.undefinedAngle";
                    _lines.Clear();
                    _points.Clear();
                }
            }
        }

        Notify();
    }

    private string Format(double v) => Measure.Format(v, _model.Header.Units);

    private void SetResults(params (string Name, string Value)[] rows)
    {
        Results.Clear();
        foreach (var (n, v) in rows)
        {
            Results.Add(new PropertyRow(n, v, IsMono: true));
        }
    }

    /// <summary>완료: 도구는 끝나고 결과와 측정선은 Esc 때까지 남는다.</summary>
    private void Finish()
    {
        Mode = MeasureMode.None;
        _lines.Clear();
    }

    private void Reset()
    {
        Mode = MeasureMode.None;
        ErrorKey = null;
        _points.Clear();
        _lines.Clear();
        Results.Clear();
    }

    private void Notify()
    {
        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(HasResults));
        OnPropertyChanged(nameof(NeedsPoint));
        OnPropertyChanged(nameof(PromptKey));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
