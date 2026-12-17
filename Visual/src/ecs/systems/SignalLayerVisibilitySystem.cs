using GlimmerWorks.Core.World.Ecs;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>Updates the signal layer visibility from the selected hotbar item.</para>
/// <para>根据当前选中的快捷栏物品更新信号层可见性。</para>
/// </summary>
[UsedImplicitly]
public class SignalLayerVisibilitySystem : GameSystem
{
    public override int Order => 10;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public override void OnTick(long deltaMs, long globalTick)
    {
        var definition = GameWorld.Inventory.SelectedItem?.Definition;
        GameWorld.SetSignalLayerVisible(definition?.ShowSignalLayer == true);
        GameWorld.SetCircuitLayerVisible(definition?.ShowCircuitLayer == true);
    }
}
