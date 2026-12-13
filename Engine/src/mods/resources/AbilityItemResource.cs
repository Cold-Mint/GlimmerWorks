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

    /// <summary>
    /// <para>
    /// Hunger consumed when this ability is inserted into a composable item and that
    /// composable item is used. The cost is added to the composable item's own use cost.
    /// Zero disables the extra cost.
    /// </para>
    /// <para>
    /// 该能力物品放入可组合物品后，可组合物品使用时额外消耗的饥饿度。
    /// 该值会与可组合物品自身的消耗相加。为零时不额外消耗。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("composed_useing_hunger_cost")]
    public float ComposedUsingHungerCost { get; set; } = 0.0F;

    /// <summary>
    /// <para>
    /// Magic consumed when this ability is inserted into a composable item and that
    /// composable item is used. The cost is added to the composable item's own magic cost.
    /// Zero disables the extra cost.
    /// </para>
    /// <para>
    /// 该能力物品放入可组合物品后，可组合物品使用时额外消耗的法术值。
    /// 该值会与可组合物品自身的法术消耗相加。为零时不额外消耗。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("composed_useing_magic_cost")]
    public float ComposedUsingMagicCost { get; set; } = 0.0F;

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var layer in AdditionalMaterialLayers)
        {
            SetRequesterPackId(layer.Material, selfPackId);
        }
    }
}