using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>An edible item that restores hunger when used.</para>
/// <para>可食用物品，使用后恢复饥饿度。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("food_item")]
public class FoodItemResource : ItemResource
{
    public FoodItemResource()
    {
        // Eating consumes the food unless data explicitly opts out.
        // 进食默认消耗一个食物，除非数据显式关闭。
        Consumable = true;
    }

    /// <summary>
    /// <para>Hunger restored per use.</para>
    /// <para>每次使用恢复的饥饿度。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("hunger_restore")]
    public float HungerRestore { get; set; } = 20.0F;

    /// <summary>
    /// <para>Cooldown between uses, in ticks. The game runs at 25 ticks per second.</para>
    /// <para>两次使用之间的冷却，单位为 Tick。游戏以每秒 25 Tick 运行。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("eat_cooldown_ticks")]
    public int EatCooldownTicks { get; set; } = 20;
}
