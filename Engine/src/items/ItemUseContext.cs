using GlimmerWorks.Engine.Items.Abilities;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>Runtime context passed to an item when it is used.</para>
/// <para>物品被使用时传入的运行时上下文。</para>
/// </summary>
public sealed class ItemUseContext
{
    /// <summary>
    /// <para>The world that owns the item use.</para>
    /// <para>执行物品使用的世界。</para>
    /// </summary>
    public required WorldContext World { get; init; }

    /// <summary>
    /// <para>The tile under the pointer.</para>
    /// <para>鼠标指向的瓦片。</para>
    /// </summary>
    public required TileVector TargetTile { get; init; }

    /// <summary>
    /// <para>The world-space collider of the user.</para>
    /// <para>使用者的世界空间碰撞体。</para>
    /// </summary>
    public BodyCollider UserCollider { get; init; }

    /// <summary>
    /// <para>The entity that used the item, when known.</para>
    /// <para>使用该物品的实体；未知时为空。</para>
    /// </summary>
    public Entity? User { get; init; }

    /// <summary>
    /// <para>Whether this is the primary action, usually the left mouse button.</para>
    /// <para>是否为主操作，通常是鼠标左键。</para>
    /// </summary>
    public ItemActions ItemAction { get; init; }

    /// <summary>
    /// <para>Maximum use range in tiles.</para>
    /// <para>最大使用距离（瓦片数）。</para>
    /// </summary>
    public float UseRangeTiles { get; init; } = 8.0F;

    /// <summary>
    /// <para>Elapsed time for this use tick, in seconds.</para>
    /// <para>本次使用 Tick 经过的时间（秒）。</para>
    /// </summary>
    public float DeltaSeconds { get; init; }

    /// <summary>
    /// <para>The global simulation tick for this use.</para>
    /// <para>本次使用对应的全局模拟 Tick。</para>
    /// </summary>
    public long CurrentTick { get; init; }

    /// <summary>
    /// <para>The orientation requested for a placeable tile.</para>
    /// <para>可放置瓦片请求的方向。</para>
    /// </summary>
    public TileRotation PlacementRotation { get; init; } = TileRotation.Deg0;

    /// <summary>
    /// <para>Shared ability cooldown state used by every item ability.</para>
    /// <para>所有物品能力共用的冷却状态。</para>
    /// </summary>
    public AbilityCooldownService? Cooldowns { get; init; }

    /// <summary>
    /// <para>
    /// Adjust hunger by a signed amount. Positive restores, negative drains. Returns the
    /// signed amount that was actually applied.
    /// </para>
    /// <para>
    /// 按带符号的数量调整饥饿度。正数恢复，负数消耗。返回实际生效的带符号数量。
    /// </para>
    /// </summary>
    public Func<float, float>? AdjustHunger { get; init; }

    /// <summary>
    /// <para>
    /// Adjust magic by a signed amount. Positive restores, negative drains. Returns the
    /// signed amount that was actually applied.
    /// </para>
    /// <para>
    /// 按带符号的数量调整法术值。正数恢复，负数消耗。返回实际生效的带符号数量。
    /// </para>
    /// </summary>
    public Func<float, float>? AdjustMagic { get; init; }

    /// <summary>
    /// <para>
    /// Ability modules currently installed in the composable item that is being used.
    /// Active modules can inspect passive modules here to build their composed behavior.
    /// </para>
    /// <para>
    /// 当前使用的可组合物品中已安装的能力模块。主动模块可以在这里查找被动模块，
    /// 以组合出自己的行为参数。
    /// </para>
    /// </summary>
    public IReadOnlyList<AbilityItem> ComposedAbilities { get; init; } = [];

    /// <summary>
    /// <para>DecorationAbilityItem</para>
    /// <para>装饰性能力物品</para>
    /// </summary>
    public IReadOnlyList<DecorationAbilityItem> DecorationAbilityItem { get; set; } = [];

    /// <summary>
    /// <para>AbilityItemIndex</para>
    /// <para>能力物品的索引</para>
    /// </summary>
    public int AbilityItemIndex { get; set; } = 0;

    /// <summary>
    /// <para>Create a copy of this context with the given composed ability modules.</para>
    /// <para>创建带有指定可组合能力模块列表的上下文副本。</para>
    /// </summary>
    public ItemUseContext WithComposedAbilities(IReadOnlyList<AbilityItem> abilities)
    {
        return new ItemUseContext
        {
            World = World,
            TargetTile = TargetTile,
            UserCollider = UserCollider,
            User = User,
            ItemAction = ItemAction,
            UseRangeTiles = UseRangeTiles,
            DeltaSeconds = DeltaSeconds,
            CurrentTick = CurrentTick,
            PlacementRotation = PlacementRotation,
            Cooldowns = Cooldowns,
            AdjustHunger = AdjustHunger,
            AdjustMagic = AdjustMagic,
            ComposedAbilities = abilities
        };
    }
}