using System.Globalization;

namespace IdpDrawingTool.Core.Model;

/// <summary>
/// DWG 핸들(64비트). 최상위 비트가 1이면 저장 전 새 객체의 임시 ID이며 파일에 쓰이지 않는다(architecture 3.3).
/// </summary>
public readonly record struct Handle(ulong Value) : IComparable<Handle>
{
    public const ulong TemporaryBit = 1UL << 63;

    public static Handle None => new(0);

    public bool IsTemporary => (Value & TemporaryBit) != 0;

    public static Handle Temporary(ulong sequence)
    {
        if (sequence == 0 || (sequence & TemporaryBit) != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sequence));
        }

        return new Handle(TemporaryBit | sequence);
    }

    public static bool TryParse(string? hex, out Handle handle)
    {
        handle = None;
        if (string.IsNullOrWhiteSpace(hex)
            || !ulong.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var v))
        {
            return false;
        }

        handle = new Handle(v);
        return true;
    }

    public int CompareTo(Handle other) => Value.CompareTo(other.Value);

    public override string ToString() => Value.ToString("X", CultureInfo.InvariantCulture);
}
