using IdpDrawingTool.Core.Model;
using AColor = ACadSharp.Color;

namespace IdpDrawingTool.Dwg.Reading;

internal static class ColorMap
{
    public static CadColor ToCore(AColor color)
    {
        if (color.IsByBlock)
        {
            return CadColor.ByBlock;
        }

        if (color.IsTrueColor)
        {
            return CadColor.FromRgb(color.R, color.G, color.B);
        }

        return color.Index is >= 1 and <= 255 ? CadColor.FromAci(color.Index) : CadColor.ByLayer;
    }

    public static AColor ToAcad(CadColor color) => color.Kind switch
    {
        ColorKind.ByBlock => AColor.ByBlock,
        ColorKind.Aci => new AColor((short)color.Aci),
        ColorKind.TrueColor => new AColor(color.R, color.G, color.B),
        _ => AColor.ByLayer,
    };
}
