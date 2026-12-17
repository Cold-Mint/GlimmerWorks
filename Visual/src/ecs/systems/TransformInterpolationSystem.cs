using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Visual.Ecs.Components;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>TransformInterpolationSystem</para>
/// <para>在每个 Tick 开始前保存当前位置，供渲染线程做插值。</para>
/// </summary>
[UsedImplicitly]
public class TransformInterpolationSystem : GameSystem
{
    private readonly List<Entity> _transforms = [];

    public override int Order => -1000;

    public override IReadOnlyList<Type> DependentComponents { get; } = [typeof(Transform2D)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        Entities.Query<Transform2D>(_transforms);
        foreach (var entity in _transforms)
        {
            var transform = Entities.GetComponent<Transform2D>(entity);
            transform.PreviousPosition = transform.Position;
            Entities.SetComponent(entity, transform);
        }
    }
}
