using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Settings;
using SkiaSharp;

namespace IdpDrawingTool.Desktop.Rendering;

/// <summary>색 해석 결과. <see cref="FollowsForeground"/>이면 ACI 7(배경 반대색, AC-47)이라 그릴 때 배경에 따라 흰색·검정이 된다.</summary>
public readonly record struct ResolvedColor(byte R, byte G, byte B, bool FollowsForeground)
{
    public static ResolvedColor Foreground => new(255, 255, 255, true);

    public SKColor ToSkia(Background bg)
    {
        if (!FollowsForeground)
        {
            return new SKColor(R, G, B);
        }

        return bg == Background.Black ? SKColors.White : SKColors.Black;
    }
}

/// <summary>ACI 256색 표(AutoCAD 규칙)와 BYLAYER·BYBLOCK 해석(architecture 5.7, AC-10, AC-47).</summary>
public static class ColorResolver
{
    private static readonly (byte R, byte G, byte B)[] Table = BuildTable();

    /// <summary>엔티티 색을 그릴 색으로. <paramref name="blockColor"/>는 블록 참조가 물려주는 색(없으면 최상위).</summary>
    public static ResolvedColor Resolve(CadColor color, Layer? layer, ResolvedColor? blockColor)
    {
        switch (color.Kind)
        {
            case ColorKind.ByBlock:
                return blockColor ?? ResolvedColor.Foreground;
            case ColorKind.ByLayer:
                return layer is { } l && l.Color.Kind is ColorKind.Aci or ColorKind.TrueColor
                    ? Resolve(l.Color, null, null)
                    : ResolvedColor.Foreground;
            case ColorKind.TrueColor:
                return new ResolvedColor(color.R, color.G, color.B, false);
            default:
                return FromAci(color.Aci);
        }
    }

    public static ResolvedColor FromAci(int index)
    {
        if (index == 7 || index is < 1 or > 255)
        {
            return ResolvedColor.Foreground;
        }

        var (r, g, b) = Table[index];
        return new ResolvedColor(r, g, b, false);
    }

    private static (byte, byte, byte)[] BuildTable()
    {
        var t = new (byte, byte, byte)[256];
        (byte, byte, byte)[] basic =
        [
            (0, 0, 0), (255, 0, 0), (255, 255, 0), (0, 255, 0), (0, 255, 255), (0, 0, 255), (255, 0, 255),
            (255, 255, 255), (128, 128, 128), (192, 192, 192),
        ];
        for (var i = 0; i < basic.Length; i++)
        {
            t[i] = basic[i];
        }

        double[] sat = [1, 0.5, 1, 0.5, 1, 0.5, 1, 0.5, 1, 0.5];
        double[] val = [1, 1, 0.65, 0.65, 0.5, 0.5, 0.3, 0.3, 0.15, 0.15];
        for (var i = 10; i <= 249; i++)
        {
            var group = (i - 10) / 10;
            var j = (i - 10) % 10;
            t[i] = Hsv(group * 15.0, sat[j], val[j]);
        }

        byte[] grays = [51, 91, 132, 173, 214, 255];
        for (var i = 0; i < grays.Length; i++)
        {
            t[250 + i] = (grays[i], grays[i], grays[i]);
        }

        return t;
    }

    private static (byte, byte, byte) Hsv(double h, double s, double v)
    {
        var c = v * s;
        var x = c * (1 - Math.Abs((h / 60 % 2) - 1));
        var m = v - c;
        var (r, g, b) = (int)(h / 60) switch
        {
            0 => (c, x, 0.0),
            1 => (x, c, 0.0),
            2 => (0.0, c, x),
            3 => (0.0, x, c),
            4 => (x, 0.0, c),
            _ => (c, 0.0, x),
        };
        return ((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
    }
}
