using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>Applies time-based durability decay to hotbar items every tick.</para>
/// <para>对快捷栏物品每 Tick 应用时间耐久损耗。</para>
/// </summary>
[UsedImplicitly]
public class ItemDurabilitySystem : GameSystem
{
    public override int Order => 910;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(PlayerComponent)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        ItemDurabilityService.UpdateHotbar(GameWorld, globalTick);
    }
}
