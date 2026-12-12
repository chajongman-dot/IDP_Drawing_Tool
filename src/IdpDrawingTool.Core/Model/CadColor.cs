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

    public static CadColor FromRgb(byte r, byte g, byte b) => new(ColorKind.TrueColor, 0, r, g, b);
}
