namespace IdpDrawingTool.Core.Model;

public enum ColorKind { ByLayer, ByBlock, Aci, TrueColor }

public readonly record struct CadColor(ColorKind Kind, int Aci = 0, byte R = 0, byte G = 0, byte B = 0)
{
    public static CadColor ByLayer => new(ColorKind.ByLayer);

    public static CadColor ByBlock => new(ColorKind.ByBlock);

    public static CadColor FromAci(int index)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(index, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, 255);
        return new CadColor(ColorKind.Aci, index);
    }

    /// <summary>ACI 색 번호(0..256)로 만든다. 0=ByBlock, 256=ByLayer, 1..255=Aci. 범위 밖이면 <see cref="ArgumentOutOfRangeException"/>.</summary>
    public static CadColor FromIndex(int index)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(index, 0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, 256);
        return index switch
        {
            0 => ByBlock,
            256 => ByLayer,
            _ => new CadColor(ColorKind.Aci, index),
        };
    }

    /// <summary><see cref="FromIndex"/>의 역변환. 트루컬러면 null.</summary>
    public int? ToIndex() => Kind switch
    {
        ColorKind.ByBlock => 0,
        ColorKind.ByLayer => 256,
        ColorKind.Aci => Aci,
        _ => null,
    };

    public static CadColor FromRgb(byte r, byte g, byte b) => new(ColorKind.TrueColor, 0, r, g, b);
}
