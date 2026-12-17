using JetBrains.Annotations;
using Tomlyn;
using Tomlyn.Serialization;

namespace GlimmerWorks.Visual.Ui.Tooltip;

[UsedImplicitly]
public class AdvancedTooltipData
{
    public const string Prefix = "advanced_tooltip:";

    [UsedImplicitly]
    [TomlPropertyName("AdvancedTooltipItemList")]
    public List<AdvancedTooltipItem> AdvancedTooltipItemList { get; set; } = [];

    public string ToToolTip()
    {
        return Prefix + TomlSerializer.Serialize(this);
    }
}