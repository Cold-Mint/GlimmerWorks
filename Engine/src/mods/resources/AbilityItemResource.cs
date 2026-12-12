using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>Base resource for items that can be used directly as an ability.</para>
/// <para>可以直接作为能力使用的物品资源基类。</para>
/// </summary>
[UsedImplicitly]
public abstract class AbilityItemResource : ItemResource
{
    /// <summary>
    /// <para>Cooldown between uses, in ticks.</para>
    /// <para>两次使用之间的冷却时间（Tick 数）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cooldown_ticks")]
    public int CooldownTicks { get; set; } = 5;


    /// <summary>
    /// <para>Material added to the composable item</para>
    /// <para>附加到可组合物品上的材质</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("additional_material_layers")]
    public List<MaterialLayer> AdditionalMaterialLayers { get; set; } = [];

    /// <summary>
    /// <para>Whether this ability item can be used without being inserted into a composable item.</para>
    /// <para>该能力物品是否可以脱离可组合物品单独使用。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("can_use_alone")]
    public bool CanUseAlone { get; set; } = true;

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var layer in AdditionalMaterialLayers)
        {
            SetRequesterPackId(layer.Material, selfPackId);
        }
    }
}