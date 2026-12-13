using System.Text.Json;
using System.Text.Json.Serialization;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Symbols;

/// <summary>라이브러리 파일(symbols.json) 한 벌. <see cref="Version"/> 1(architecture 5.14.4).</summary>
public sealed record UserSymbolFile
{
    public int Version { get; init; } = 1;

    public List<UserSymbolRecord> Symbols { get; init; } = [];
}

/// <summary>저장된 내 심볼 하나. 이름·모양·생성 시각·Id만 담는다(AC-321).</summary>
public sealed record UserSymbolRecord
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string CreatedUtc { get; init; } = string.Empty;

    public List<ShapeRecord> Shapes { get; init; } = [];
}

/// <summary>모양 하나. 좌표는 기준점이 원점이다. 종류별로 쓰는 필드만 채운다.</summary>
public sealed record ShapeRecord
{
    /// <summary>"line" | "circle" | "arc" | "poly" | "text".</summary>
    public string Kind { get; init; } = string.Empty;

    public double X1 { get; init; }

    public double Y1 { get; init; }

    public double X2 { get; init; }

    public double Y2 { get; init; }

    public double R { get; init; }

    /// <summary>호의 시작·끝 각도(라디안).</summary>
    public double A1 { get; init; }

    public double A2 { get; init; }

    public bool Closed { get; init; }

    /// <summary>폴리선 꼭짓점: [x, y, bulge].</summary>
    public List<double[]>? Points { get; init; }

    public string? Text { get; init; }

    public double Height { get; init; }

    public double Rotation { get; init; }

    public double WidthFactor { get; init; } = 1;

    public double Oblique { get; init; }

    public string? Style { get; init; }

    public int HAlign { get; init; }

    public int VAlign { get; init; }

    public double? AlignX { get; init; }

    public double? AlignY { get; init; }
}

public enum LibraryState { Ok, Missing, Corrupt, NewerVersion, IoError }

/// <summary>라이브러리 읽기 결과. <see cref="Skipped"/>는 검증에 실패해 쓰지 않은 심볼 수.</summary>
public sealed record LibraryLoadResult(IReadOnlyList<SymbolDefinition> Symbols, LibraryState State, int Skipped = 0)
{
    public static LibraryLoadResult Empty { get; } = new([], LibraryState.Missing);

    /// <summary>"내 심볼을 불러오지 못했습니다" 안내가 필요한가.</summary>
    public bool HasProblem => State is LibraryState.Corrupt or LibraryState.NewerVersion or LibraryState.IoError || Skipped > 0;
}

public enum LibraryError { None, Locked, NewerVersion, Io, Duplicate, NotFound, InvalidName, TooMany }

public sealed record LibrarySaveResult(LibraryError Error)
{
    public bool Ok => Error == LibraryError.None;

    public static LibrarySaveResult Success { get; } = new(LibraryError.None);
}

/// <summary>사용자 심볼 라이브러리 저장소(architecture 5.14.4). 구현은 Desktop(파일). 시험은 가짜를 쓴다.</summary>
public interface ISymbolLibraryStore
{
    LibraryLoadResult Load();

    LibrarySaveResult Add(UserSymbolRecord record);

    LibrarySaveResult Rename(string id, string newName);

    LibrarySaveResult Delete(string id);
}

/// <summary>JSON ↔ 레코드 ↔ <see cref="SymbolDefinition"/> 변환과 읽기 검증(IO 없음). 검증을 통과한 심볼만 쓴다.</summary>
public static class UserSymbolCodec
{
    public const int MaxFileBytes = 10 * 1024 * 1024;
    public const int MaxSymbols = 500;
    public const int MaxShapes = 1000;
    public const double MaxCoordinate = 1e12;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.Strict,
    };

    public static string Serialize(UserSymbolFile file) => JsonSerializer.Serialize(file, Options);

    /// <summary>읽은 결과: 상태, 검증을 통과한 레코드, 버린 수.</summary>
    public sealed record Parsed(LibraryState State, List<UserSymbolRecord> Records, int Skipped);

    public static Parsed Parse(string json)
    {
        if (json.Length > MaxFileBytes)
        {
            return new Parsed(LibraryState.Corrupt, [], 0);
        }

        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 16 });
            if (doc.RootElement.ValueKind != JsonValueKind.Object
                || !doc.RootElement.TryGetProperty("version", out var ver) || ver.ValueKind != JsonValueKind.Number || !ver.TryGetInt32(out var version))
            {
                return new Parsed(LibraryState.Corrupt, [], 0);
            }

            if (version > 1)
            {
                return new Parsed(LibraryState.NewerVersion, [], 0);
            }

            if (version < 1 || !doc.RootElement.TryGetProperty("symbols", out var arr) || arr.ValueKind != JsonValueKind.Array || arr.GetArrayLength() > MaxSymbols)
            {
                return new Parsed(LibraryState.Corrupt, [], 0);
            }

            var records = new List<UserSymbolRecord>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var skipped = 0;
            foreach (var item in arr.EnumerateArray())
            {
                UserSymbolRecord? rec = null;
                try
                {
                    rec = item.Deserialize<UserSymbolRecord>(Options);
                }
                catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException)
                {
                    // 이 심볼만 버린다.
                }

                if (rec is null || !IsValid(rec) || !ids.Add(rec.Id) || !names.Add(SymbolNameRules.Normalize(rec.Name)))
                {
                    skipped++;
                    continue;
                }

                records.Add(rec);
            }

            return new Parsed(LibraryState.Ok, records, skipped);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException)
        {
            return new Parsed(LibraryState.Corrupt, [], 0);
        }
    }

    public static bool IsValid(UserSymbolRecord r)
    {
        if (string.IsNullOrWhiteSpace(r.Id) || r.Id.Length > 64 || r.Shapes is null || r.Shapes.Count == 0 || r.Shapes.Count > MaxShapes)
        {
            return false;
        }

        if (SymbolNameRules.Validate(r.Name, []) is not null || !r.Shapes.All(IsValid))
        {
            return false;
        }

        return true;
    }

    private static bool Coord(double v) => double.IsFinite(v) && Math.Abs(v) <= MaxCoordinate;

    /// <summary>도형 레코드가 모두 저장 한도 안인가(이름은 보지 않는다).</summary>
    public static bool AreShapesValid(IReadOnlyList<ShapeRecord> shapes) => shapes.Count is > 0 and <= MaxShapes && shapes.All(IsValid);

    private static bool IsValid(ShapeRecord s) => s.Kind switch
    {
        "line" => Coord(s.X1) && Coord(s.Y1) && Coord(s.X2) && Coord(s.Y2),
        "circle" => Coord(s.X1) && Coord(s.Y1) && Coord(s.R) && s.R > 0,
        "arc" => Coord(s.X1) && Coord(s.Y1) && Coord(s.R) && s.R > 0 && double.IsFinite(s.A1) && double.IsFinite(s.A2),
        "poly" => s.Points is { Count: >= 2 } p && p.Count <= 100_000 && p.All(v => v is { Length: 3 } && Coord(v[0]) && Coord(v[1]) && double.IsFinite(v[2])),
        "text" => s.Text is { Length: > 0 and <= 4096 } && Coord(s.X1) && Coord(s.Y1) && double.IsFinite(s.Height) && s.Height > 0 && s.Height <= MaxCoordinate
            && double.IsFinite(s.Rotation) && double.IsFinite(s.WidthFactor) && s.WidthFactor > 0 && double.IsFinite(s.Oblique)
            && (s.AlignX is null || Coord(s.AlignX.Value)) && (s.AlignY is null || Coord(s.AlignY.Value)),
        _ => false,
    };

    /// <summary>레코드 → 정의. 임시 핸들을 새로 매긴다(Handle.Preview 표지값). 검증을 통과한 레코드만 넘긴다.</summary>
    public static SymbolDefinition ToDefinition(UserSymbolRecord r)
    {
        ulong seq = 1UL << 40;
        var shapes = new List<Entity>(r.Shapes.Count);
        foreach (var s in r.Shapes)
        {
            var h = Handle.Temporary(++seq);
            shapes.Add(s.Kind switch
            {
                "line" => new LineEntity(h, "0", CadColor.ByBlock, "ByBlock", new Point2(s.X1, s.Y1), new Point2(s.X2, s.Y2)),
                "circle" => new CircleEntity(h, "0", CadColor.ByBlock, "ByBlock", new Point2(s.X1, s.Y1), s.R),
                "arc" => new ArcEntity(h, "0", CadColor.ByBlock, "ByBlock", new Point2(s.X1, s.Y1), s.R, s.A1, s.A2),
                "poly" => new PolylineEntity(
                    h, "0", CadColor.ByBlock, "ByBlock",
                    [.. s.Points!.Select(v => new PolylineVertex(new Point2(v[0], v[1]), v[2]))], s.Closed, PolylineSource.LightWeight, 0),
                _ => new TextEntity(
                    h, "0", CadColor.ByBlock, "ByBlock", s.Text!, new Point2(s.X1, s.Y1), s.Height, s.Rotation, s.WidthFactor, s.Oblique,
                    string.IsNullOrEmpty(s.Style) ? "Standard" : s.Style, s.HAlign, s.VAlign,
                    s.AlignX is { } ax && s.AlignY is { } ay ? new Point2(ax, ay) : null),
            });
        }

        var name = SymbolNameRules.Normalize(r.Name);
        return new SymbolDefinition(r.Id, SymbolSource.User, SymbolDefinition.UserPrefix + name, null, name, shapes, SymbolBounds.Of(shapes));
    }

    /// <summary>정의 → 레코드(저장용). 지원하지 않는 종류는 건너뛴다.</summary>
    public static UserSymbolRecord ToRecord(SymbolDefinition def, DateTime createdUtc) => new()
    {
        Id = def.Id,
        Name = def.UserName ?? string.Empty,
        CreatedUtc = createdUtc.ToString("o", System.Globalization.CultureInfo.InvariantCulture),
        Shapes = [.. def.Shapes.Select(ToShape).OfType<ShapeRecord>()],
    };

    private static ShapeRecord? ToShape(Entity e) => e switch
    {
        LineEntity l => new ShapeRecord { Kind = "line", X1 = l.Start.X, Y1 = l.Start.Y, X2 = l.End.X, Y2 = l.End.Y },
        CircleEntity c => new ShapeRecord { Kind = "circle", X1 = c.Center.X, Y1 = c.Center.Y, R = c.Radius },
        ArcEntity a => new ShapeRecord { Kind = "arc", X1 = a.Center.X, Y1 = a.Center.Y, R = a.Radius, A1 = a.StartAngle, A2 = a.EndAngle },
        PolylineEntity p => new ShapeRecord { Kind = "poly", Closed = p.IsClosed, Points = [.. p.Vertices.Select(v => new[] { v.Point.X, v.Point.Y, v.Bulge })] },
        TextEntity t => new ShapeRecord
        {
            Kind = "text",
            Text = t.Text,
            X1 = t.Insert.X,
            Y1 = t.Insert.Y,
            Height = t.Height,
            Rotation = t.Rotation,
            WidthFactor = t.WidthFactor,
            Oblique = t.Oblique,
            Style = t.Style,
            HAlign = t.HAlign,
            VAlign = t.VAlign,
            AlignX = t.AlignPoint?.X,
            AlignY = t.AlignPoint?.Y,
        },
        _ => null,
    };
}

/// <summary>심볼 모양의 경계 상자(문자는 높이·글자 수로 어림한다).</summary>
public static class SymbolBounds
{
    public static Extents2 Of(IEnumerable<Entity> shapes)
    {
        var pts = new List<Point2>();
        foreach (var e in shapes)
        {
            switch (e)
            {
                case LineEntity l:
                    pts.Add(l.Start);
                    pts.Add(l.End);
                    break;
                case CircleEntity c:
                    pts.Add(new Point2(c.Center.X - c.Radius, c.Center.Y - c.Radius));
                    pts.Add(new Point2(c.Center.X + c.Radius, c.Center.Y + c.Radius));
                    break;
                case ArcEntity a:
                    AddArc(pts, a);
                    break;
                case PolylineEntity p:
                    pts.AddRange(p.Vertices.Select(v => v.Point));
                    break;
                case TextEntity t:
                    var w = t.Height * 0.6 * Math.Max(1, t.Text.Length) * t.WidthFactor;
                    pts.Add(t.Insert);
                    pts.Add(new Point2(t.Insert.X + (w * Math.Cos(t.Rotation)), t.Insert.Y + (w * Math.Sin(t.Rotation))));
                    pts.Add(new Point2(t.Insert.X - (t.Height * Math.Sin(t.Rotation)), t.Insert.Y + (t.Height * Math.Cos(t.Rotation))));
                    break;
            }
        }

        return pts.Count == 0 ? new Extents2(new Point2(0, 0), new Point2(0, 0)) : ExtentsOps.Of(pts);
    }

    private static void AddArc(List<Point2> pts, ArcEntity a)
    {
        var start = RotationMath.NormalizeAngle(a.StartAngle);
        var sweep = RotationMath.NormalizeAngle(a.EndAngle) - start;
        if (sweep <= 0)
        {
            sweep += 2 * Math.PI;
        }

        pts.Add(new Point2(a.Center.X + (a.Radius * Math.Cos(start)), a.Center.Y + (a.Radius * Math.Sin(start))));
        pts.Add(new Point2(a.Center.X + (a.Radius * Math.Cos(start + sweep)), a.Center.Y + (a.Radius * Math.Sin(start + sweep))));
        for (var k = 0; k < 4; k++)
        {
            var q = k * Math.PI / 2;
            var rel = RotationMath.NormalizeAngle(q - start);
            if (rel <= sweep)
            {
                pts.Add(new Point2(a.Center.X + (a.Radius * Math.Cos(q)), a.Center.Y + (a.Radius * Math.Sin(q))));
            }
        }
    }
}
