using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>Updates world-space visual particles each simulation tick.</para>
/// <para>每个模拟 Tick 更新世界空间中的视觉粒子。</para>
/// </summary>
[UsedImplicitly]
public class ParticleSystem : GameSystem
{
    public override int Order => 260;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public override void OnTick(long deltaMs, long globalTick)
    {
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        if (deltaSeconds > 0.0F)
        {
            GameWorld.Particles.Update(deltaSeconds);
        }
    }
}
