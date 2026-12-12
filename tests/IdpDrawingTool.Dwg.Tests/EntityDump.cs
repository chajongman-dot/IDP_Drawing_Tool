using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>레코드·목록을 값으로 비교하기 위한 문자열 덤프. 실수는 소수 9자리(허용 오차 1e-9)로 맞춘다.</summary>
internal static class EntityDump
{
    public static string Of(object? value, bool includeHandles = true)
    {
        var sb = new StringBuilder();
        Write(sb, value, includeHandles);
        return sb.ToString();
    }

    private static void Write(StringBuilder sb, object? v, bool handles)
    {
        switch (v)
        {
            case null:
                sb.Append("null");
                break;
            case double d:
                sb.Append(Math.Round(d, 9).ToString("F9", CultureInfo.InvariantCulture));
                break;
            case string s:
                sb.Append('"').Append(s).Append('"');
                break;
            case Handle h:
                sb.Append(handles ? "H" + h : "H");
                break;
            case IEnumerable e:
                sb.Append('[');
                foreach (var item in e)
                {
                    Write(sb, item, handles);
                    sb.Append(',');
                }

                sb.Append(']');
                break;
            default:
                var t = v.GetType();
                if (t.IsPrimitive || t.IsEnum)
                {
                    sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture));
                    break;
                }

                sb.Append(t.Name).Append('{');
                foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.GetIndexParameters().Length == 0 && p.Name != "Kind" && p.Name != "IsFinite" && p.Name != "IsTemporary"))
                {
                    sb.Append(p.Name).Append('=');
                    Write(sb, p.GetValue(v), handles);
                    sb.Append(';');
                }

                sb.Append('}');
                break;
        }
    }
}
