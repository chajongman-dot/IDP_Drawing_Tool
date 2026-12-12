using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Tables;
using ACadSharp.XData;

/// <summary>문서를 비교 가능한 평면 기록으로 바꾼다 (리플렉션 기반, 공개 속성만).</summary>
class EntRec
{
    public string Owner = "";
    public int Ordinal;
    public ulong Handle;
    public string Type = "";
    public Dictionary<string, object?> Props = new();
    public string XData = "";
}

class Snap
{
    public List<EntRec> Entities = new();
    public Dictionary<string, Dictionary<string, object?>> Tables = new();   // "Layers/NAME" -> props
    public Dictionary<string, ulong> BlockHandles = new();
    public Dictionary<string, int> BlockCounts = new();
    public List<string> RootDictKeys = new();
    public Dictionary<string, string> Misc = new();
    public ulong HandleSeed;
    public string Version = "";
}

static class Snapshotter
{
    static readonly HashSet<string> Skip = new()
    {
        "Handle","Owner","Document","Reactors","ExtendedData","XDictionary","Entities","ObjectName","ObjectType","SubclassMarker",
        "DxfName","DxfClass","Records","Edges" /*Hatch path edges는 별도 처리하지 않고 아래 일반 열거로*/, "ArrowBlock", "Flags1"
    };

    public static Snap Take(CadDocument doc)
    {
        var s = new Snap { Version = doc.Header.Version.ToString(), HandleSeed = doc.Header.HandleSeed };
        foreach (var br in doc.BlockRecords)
        {
            s.BlockHandles[br.Name] = br.Handle;
            s.BlockCounts[br.Name] = br.Entities.Count();
            int ord = 0;
            foreach (var e in br.Entities)
            {
                var r = new EntRec { Owner = br.Name, Ordinal = ord++, Handle = e.Handle, Type = e.ObjectName };
                Flatten(e, "", r.Props, 0);
                r.XData = XD(e);
                s.Entities.Add(r);
            }
        }
        void Tab<T>(string name, IEnumerable<T> items) where T : TableEntry
        {
            foreach (var t in items)
            {
                var d = new Dictionary<string, object?>();
                Flatten(t, "", d, 0);
                d["_handle"] = (long)t.Handle;
                s.Tables[$"{name}/{t.Name}"] = d;
            }
        }
        Tab("Layers", doc.Layers);
        Tab("TextStyles", doc.TextStyles);
        Tab("DimStyles", doc.DimensionStyles);
        Tab("LineTypes", doc.LineTypes);
        Tab("AppIds", doc.AppIds);
        foreach (var k in doc.RootDictionary.EntryNames) s.RootDictKeys.Add(k);
        s.RootDictKeys.Sort(StringComparer.Ordinal);
        s.Misc["Layouts"] = string.Join("|", doc.Layouts.Select(l => $"{l.Name}:vp={l.Viewports.Count()}:blk={l.AssociatedBlock?.Name}"));
        s.Misc["Groups"] = string.Join("|", doc.Groups.Select(g => $"{g.Name}:{string.Join(",", g.Entities.Select(x => x.Handle.ToString("X")))}"));
        return s;
    }

    static string XD(CadObject o)
    {
        try
        {
            var sb = new StringBuilder();
            foreach (var kv in o.ExtendedData)
            {
                sb.Append(kv.Key.Name).Append('{');
                foreach (var rec in kv.Value.Records) sb.Append(rec.GetType().Name).Append('=').Append(rec.GetType().GetProperty("Value")?.GetValue(rec)).Append(';');
                sb.Append('}');
            }
            return sb.ToString();
        }
        catch (Exception ex) { return "XDATA-ERR:" + ex.GetType().Name; }
    }

    static bool IsSimple(Type t) => t.IsPrimitive || t == typeof(string) || t.IsEnum || t == typeof(decimal);

    public static void Flatten(object? o, string prefix, Dictionary<string, object?> d, int depth)
    {
        if (o == null) { d[prefix] = null; return; }
        var t = o.GetType();
        if (IsSimple(t)) { d[prefix] = o is float f ? (double)f : o; return; }
        if (depth > 4) return;
        if (o is CadObject co && depth > 0)
        {
            // 참조 객체는 이름만 (순환 방지)
            d[prefix] = (co as TableEntry)?.Name ?? co.GetType().Name;
            return;
        }
        if (o is IEnumerable en && o is not string)
        {
            int i = 0;
            foreach (var x in en)
            {
                if (i > 2000) break;
                Flatten(x, $"{prefix}[{i}]", d, x is Entity ? 0 : depth + 1);
                i++;
            }
            d[prefix + ".#"] = i;
            return;
        }
        foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (p.GetIndexParameters().Length > 0) continue;
            if (Skip.Contains(p.Name) && !(p.Name == "Edges")) continue;
            if (p.Name is "Edges" && depth == 0) { }
            object? v;
            try { v = p.GetValue(o); } catch { continue; }
            var pt = p.PropertyType;
            // CadObject 참조 속성 -> 이름
            if (v is CadObject cv)
            {
                if (depth == 0 && p.Name is "Layer" or "Style" or "LineType" or "Block" or "AssociatedBlock" or "TextStyle" or "DimensionStyle" or "Linetype" || v is TableEntry)
                    d[prefix + p.Name] = (cv as TableEntry)?.Name ?? cv.GetType().Name;
                continue;
            }
            if (v is Delegate) continue;
            string key = prefix == "" ? p.Name : prefix + "." + p.Name;
            if (v == null) { d[key] = null; continue; }
            Flatten(v, key, d, depth + 1);
        }
    }
}

static class Cmp
{
    public const double Tol = 1e-9;

    public sealed class Result
    {
        public int EntitiesA, EntitiesB;
        public int KindDiff, LayerDiff, CoordDiff, TextDiff, BlockDiff, ColorDiff, OtherPropDiff, HandleDiff, XDataDiff, OrderDiff;
        public double MaxCoordDelta;
        public int BlockSetDiff, TableDiff;
        public bool HandleSetEqual;
        public List<string> Notes = new();
        public Dictionary<string, (int n, string ex)> Agg = new();
        public int ZeroCount => KindDiff + LayerDiff + CoordDiff + TextDiff + BlockDiff;
    }

    static string Cat(string key, object? a)
    {
        string k = key.ToLowerInvariant();
        if (k.Contains("transparency") || k.Contains("bylayer") || k.Contains("byblock")) return "other";
        if (k.Contains("layer")) return "layer";
        if (k.Contains("color") ) return "color";
        if (k.Contains("block")) return "block";
        if (k.EndsWith("value") || k.Contains("text") || k.Contains("tag") || k.Contains("name")) return a is string ? "text" : "other";
        if (a is double) return "coord";
        return "other";
    }

    public static Result Compare(Snap a, Snap b, bool compareHandles = true)
    {
        var r = new Result { EntitiesA = a.Entities.Count, EntitiesB = b.Entities.Count };
        // 블록 집합
        var an = a.BlockCounts.Keys.ToHashSet(); var bn = b.BlockCounts.Keys.ToHashSet();
        foreach (var n in an.Except(bn)) { r.BlockSetDiff++; r.Notes.Add($"블록 없어짐: {n}"); }
        foreach (var n in bn.Except(an)) { r.BlockSetDiff++; r.Notes.Add($"블록 새로 생김: {n}"); }
        foreach (var n in an.Intersect(bn)) if (a.BlockCounts[n] != b.BlockCounts[n]) { r.BlockSetDiff++; r.Notes.Add($"블록 {n} 객체 수 {a.BlockCounts[n]} -> {b.BlockCounts[n]}"); }
        var bBy = b.Entities.GroupBy(e => e.Owner).ToDictionary(g => g.Key, g => g.ToList());
        var aBy = a.Entities.GroupBy(e => e.Owner).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var (owner, la) in aBy)
        {
            if (!bBy.TryGetValue(owner, out var lb)) continue;
            for (int i = 0; i < Math.Min(la.Count, lb.Count); i++)
            {
                var x = la[i]; var y = lb[i];
                if (x.Type != y.Type) { r.KindDiff++; r.Notes.Add($"종류 불일치 {owner}#{i}: {x.Type} -> {y.Type}"); continue; }
                if (compareHandles && x.Handle != y.Handle) { r.HandleDiff++; if (r.HandleDiff <= 5) r.Notes.Add($"핸들 불일치 {owner}#{i} {x.Type}: {x.Handle:X} -> {y.Handle:X}"); }
                if (x.XData != y.XData) { r.XDataDiff++; r.Notes.Add($"XDATA 불일치 {x.Type}@{x.Handle:X}: '{x.XData}' -> '{y.XData}'"); }
                foreach (var key in x.Props.Keys.Union(y.Props.Keys))
                {
                    x.Props.TryGetValue(key, out var va); y.Props.TryGetValue(key, out var vb);
                    if (EqVal(va, vb, out double dd)) { continue; }
                    string cat = Cat(key, va ?? vb);
                    switch (cat)
                    {
                        case "layer": r.LayerDiff++; break;
                        case "block": r.BlockDiff++; break;
                        case "text": r.TextDiff++; break;
                        case "color": r.ColorDiff++; break;
                        case "coord": r.CoordDiff++; r.MaxCoordDelta = Math.Max(r.MaxCoordDelta, dd); break;
                        default: r.OtherPropDiff++; break;
                    }
                    var ak = $"{cat} | {x.Type} | {System.Text.RegularExpressions.Regex.Replace(key, @"\[\d+\]", "[n]")}";
                    r.Agg.TryGetValue(ak, out var cur);
                    r.Agg[ak] = (cur.n + 1, cur.n == 0 ? $"@{x.Handle:X} {Fmt(va)} -> {Fmt(vb)}" : cur.ex);
                }
            }
            if (la.Count != lb.Count) { r.KindDiff += Math.Abs(la.Count - lb.Count); }
        }
        r.HandleSetEqual = a.Entities.Select(e => e.Handle).OrderBy(h => h).SequenceEqual(b.Entities.Select(e => e.Handle).OrderBy(h => h));
        foreach (var (k, va) in a.Tables)
        {
            if (!b.Tables.TryGetValue(k, out var vb)) { r.TableDiff++; r.Notes.Add($"테이블 항목 없어짐: {k}"); continue; }
            foreach (var key in va.Keys.Union(vb.Keys))
            {
                va.TryGetValue(key, out var p); vb.TryGetValue(key, out var q);
                if (key == "_handle") { if (compareHandles && !Equals(p, q)) { r.TableDiff++; r.Notes.Add($"테이블 핸들 불일치 {k}"); } continue; }
                if (!EqVal(p, q, out _)) { r.TableDiff++; if (r.Notes.Count < 80) r.Notes.Add($"테이블 속성 불일치 {k}.{key}: {Fmt(p)} -> {Fmt(q)}"); }
            }
        }
        foreach (var k in b.Tables.Keys.Except(a.Tables.Keys)) { r.Notes.Add($"테이블 항목 새로 생김(참고): {k}"); }
        return r;
    }

    public static string Fmt(object? o) => o is double d ? d.ToString("R", CultureInfo.InvariantCulture) : o?.ToString() ?? "null";

    public static bool EqVal(object? a, object? b, out double delta)
    {
        delta = 0;
        if (a is double x && b is double y)
        {
            if (double.IsNaN(x) && double.IsNaN(y)) return true;
            if (double.IsInfinity(x) && x == y) return true;
            delta = Math.Abs(x - y);
            return delta <= Tol;
        }
        return Equals(a, b);
    }
}
