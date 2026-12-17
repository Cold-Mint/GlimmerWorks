using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Visual.Ecs.Components;
using GlimmerWorks.Visual.Items;
using GlimmerWorks.Visual.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Ecs.systems;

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
