namespace GlimmerWorks.Core.Math.Color;

/// <summary>
/// <para>Helpers for parsing data-pack hexadecimal colors.</para>
/// <para>数据包十六进制颜色解析辅助方法。</para>
/// </summary>
public static class ColorParser
{
    public static Color Parse(string? value, Color fallback)
    {
        value = value?.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return fallback;
        }

        value = value.TrimStart('#');
        if (value.Length is not (6 or 8) ||
            !uint.TryParse(value, System.Globalization.NumberStyles.HexNumber, null, out var packed))
        {
            return fallback;
        }

        if (value.Length == 6)
        {
            return new Color(
                (int)((packed >> 16) & 0xFF),
                (int)((packed >> 8) & 0xFF),
                (int)(packed & 0xFF));
        }

        return new Color(
            (int)((packed >> 24) & 0xFF),
            (int)((packed >> 16) & 0xFF),
            (int)((packed >> 8) & 0xFF),
            (int)(packed & 0xFF));
    }
}
