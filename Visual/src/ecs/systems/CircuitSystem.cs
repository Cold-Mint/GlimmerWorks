using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>Drives the dimension circuit runtime after chunk streaming and before lighting.</para>
/// <para>在区块流式加载之后、光照之前驱动维度电路运行时。</para>
/// </summary>
[UsedImplicitly]
public class CircuitSystem : GameSystem
{
    public override int Order => 500;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public override void OnTick(long deltaMs, long globalTick)
    {
        World.CircuitRuntime.Tick(globalTick, deltaMs);
        GameWorld.CircuitVisual.Publish(World.CircuitRuntime.CaptureVisualSnapshot());
    }
}
