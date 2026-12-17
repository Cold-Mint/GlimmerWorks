using FontStashSharp;
using GlimmerWorks.Visual.Ui.Theme;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Visual.Ui.Tooltip;

[UsedImplicitly]
public class AdvancedTooltipItem
{
    [UsedImplicitly]
    [TomlPropertyName("text")]
    public string? Text { get; set; }

    /// <summary>
    /// <para>Text style used to choose a default color.</para>
    /// <para>用于选择默认颜色的文本样式。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlIgnore]
    public TooltipTextStyle Style { get; set; } = TooltipTextStyle.Normal;

    [UsedImplicitly]
    [TomlPropertyName("style")]
    public string StyleName
    {
        get => Style.ToString();
        set => Style = Enum.TryParse<TooltipTextStyle>(value, ignoreCase: true, out var style)
            ? style
            : TooltipTextStyle.Normal;
    }

    /// <summary>
    /// <para>Text size from the game theme.</para>
    /// <para>使用游戏主题中的文本大小。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlIgnore]
    public ThemeFontKind Size { get; set; } = ThemeFontKind.Small;

    [UsedImplicitly]
    [TomlPropertyName("size")]
    public string SizeName
    {
        get => Size.ToString();
        set => Size = Enum.TryParse<ThemeFontKind>(value, ignoreCase: true, out var size)
            ? size
            : ThemeFontKind.Small;
    }

    /// <summary>
    /// <para>LineBreak</para>
    /// <para>是否换行</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("line_break")]
    public bool LineBreak { get; set; }
}