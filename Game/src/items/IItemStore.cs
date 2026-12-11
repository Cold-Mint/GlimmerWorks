using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>A stack store that recipes can read from and write to.</para>
/// <para>可以被配方读取和写入的物品存储。</para>
/// </summary>
public interface IItemStore
{
    /// <summary>
    /// <para>Increments whenever the store contents change.</para>
    /// <para>存储内容变化时递增的版本号。</para>
    /// </summary>
    int Revision { get; }

    /// <summary>
    /// <para>Snapshot of the non-empty stacks in this store.</para>
    /// <para>存储中非空物品堆叠的快照。</para>
    /// </summary>
    IReadOnlyList<ItemStack> GetStacks();

    /// <summary>
    /// <para>Add a stack, merging with existing stacks when possible.</para>
    /// <para>加入物品堆叠，并尽量与已有堆叠合并。</para>
    /// </summary>
    bool TryAddItem(ItemStack stack);

    /// <summary>
    /// <para>Consume the exact inputs of a recipe. Nothing is consumed when inputs are missing.</para>
    /// <para>消耗配方所需的材料。材料不足时不会消耗任何物品。</para>
    /// </summary>
    bool TryConsumeRecipeInputs(GameAppContext appContext, RecipeResource recipe);
}
