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
    /// <para>Create an ability item resource with default durability.</para>
    /// <para>创建默认带有耐久度的能力物品资源。</para>
    /// </summary>
    protected AbilityItemResource()
    {
        MaxDurability = 100.0F;
    }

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
    /// The signed hunger change applied when this ability is inserted into a composable item
    /// and that composable item is used. Positive values restore hunger, negative values drain it.
    /// </para>
    /// <para>
    /// 该能力物品放入可组合物品后，可组合物品使用时造成的带符号饥饿变化。
    /// 正数恢复，负数消耗。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("composed_using_hunger_delta")]
    public float ComposedUsingHungerDelta { get; set; }

    /// <summary>
    /// <para>
    /// The signed magic change applied when this ability is inserted into a composable item
    /// and that composable item is used. Positive values restore magic, negative values drain it.
    /// </para>
    /// <para>
    /// 该能力物品放入可组合物品后，可组合物品使用时造成的带符号法术变化。
    /// 正数恢复，负数消耗。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("composed_using_magic_delta")]
    public float ComposedUsingMagicDelta { get; set; }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var layer in AdditionalMaterialLayers)
        {
            SetRequesterPackId(layer.Material, selfPackId);
        }
    }
}