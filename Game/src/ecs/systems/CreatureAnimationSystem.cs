using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Advances creature skeletal animation clips based on horizontal movement. Rendering
/// samples the selected clip and frame from the creature component.
/// </para>
/// <para>
/// 根据水平移动推进生物骨骼动画。渲染时从生物组件读取当前片段和帧。
/// </para>
/// </summary>
[UsedImplicitly]
public class CreatureAnimationSystem : GameSystem
{
    private readonly List<Entity> _creatures = [];

    public override int Order => 850;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(CreatureComponent)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        if (deltaSeconds <= 0.0F)
        {
            return;
        }

        Entities.Query<CreatureComponent>(_creatures);
        foreach (var entity in _creatures)
        {
            if (!Entities.TryGetComponent<CreatureComponent>(entity, out var creature) ||
                creature.SkeletalAnimation is not { IsValid: true })
            {
                continue;
            }

            var animation = AppContext.DataRepository.Get<SkeletalAnimationResource>(
                creature.SkeletalAnimation);
            if (animation == null || animation.Clips.Count == 0)
            {
                continue;
            }

            var moving = Entities.TryGetComponent<VelocityComponent>(entity, out var velocity) &&
                         MathF.Abs(velocity.Value.X) > 5.0F;
            var clip = animation.FindClip(moving ? "walk" : "idle") ?? animation.FindClip(null);
            if (clip == null)
            {
                continue;
            }

            if (!string.Equals(creature.AnimationClip, clip.Id, StringComparison.OrdinalIgnoreCase))
            {
                creature.AnimationClip = clip.Id;
                creature.AnimationTime = 0.0F;
            }

            creature.AnimationTime += deltaSeconds;
            if (!clip.Loop && clip.Frames.Count > 0)
            {
                var duration = MathF.Max(0.001F, clip.FrameTime) * clip.Frames.Count;
                creature.AnimationTime = MathF.Min(creature.AnimationTime, duration);
            }

            Entities.SetComponent(entity, creature);
        }
    }
}
