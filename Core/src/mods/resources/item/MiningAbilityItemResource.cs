using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Items;
using GlimmerWorks.Core.Mods.Resources.Item;
using JetBrains.Annotations;
using Tomlyn.Serialization;
using GlimmerWorks.Core.World.Tile;

namespace GlimmerWorks.Core.Mods.Resources.Item;

/// <summary>
/// <para>An ability item that mines tiles.</para>
/// <para>可以挖掘瓦片的能力物品。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("mining_ability_item")]
public class MiningAbilityItemResource : AbilityItemResource
{
    public MiningAbilityItemResource()
    {
        Action = ItemActions.Main;
    }

    /// <summary>
    /// <para>Layers this tool can mine, using the TileLayerTypes bit values.</para>
    /// <para>该工具可以挖掘的图层，使用 TileLayerTypes 的位值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("mineable_layers")]
    public int MineableLayers { get; set; }

    /// <summary>
    /// <para>Maximum mining distance in tiles.</para>
    /// <para>最大挖掘距离（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("mining_range")]
    public float MiningRange { get; set; } = 5.0F;

    /// <summary>
    /// <para>Mining efficiency multiplier.</para>
    /// <para>挖掘效率倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("mining_efficiency")]
    public float MiningEfficiency { get; set; } = 1.0F;
}
