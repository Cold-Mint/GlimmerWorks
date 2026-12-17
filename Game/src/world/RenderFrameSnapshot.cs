using System.Numerics;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World.Data;

namespace GlimmerWorks.Game.World;

public sealed class RenderFrameSnapshot
{
    public static RenderFrameSnapshot Empty { get; } = new();

    /// <summary>
    /// <para>Interpolated transforms of every renderable sprite entity.</para>
    /// <para>所有可渲染精灵实体的插值变换。</para>
    /// </summary>
    public IReadOnlyDictionary<Entity, RenderTransform> Transforms { get; init; } =
        new Dictionary<Entity, RenderTransform>();

    /// <summary>
    /// <para>Sprite components captured on the tick thread for safe render-thread reads.</para>
    /// <para>在 Tick 线程捕获的精灵组件，供渲染线程安全读取。</para>
    /// </summary>
    public IReadOnlyDictionary<Entity, SpriteComponent> Sprites { get; init; } =
        new Dictionary<Entity, SpriteComponent>();

    /// <summary>
    /// <para>World-space visual particles captured on the tick thread.</para>
    /// <para>在 Tick 线程捕获的世界空间视觉粒子。</para>
    /// </summary>
    public IReadOnlyList<RenderParticle> Particles { get; init; } = [];

    public bool HasPlayer { get; init; }

    public Entity PlayerEntity { get; init; }

    public Vector2 PlayerPrevious { get; init; }

    public Vector2 PlayerCurrent { get; init; }

    public BodyCollider PlayerCollider { get; init; }

    public Size PlayerBodySize { get; init; }

    public float PlayerHealth { get; init; }

    public float PlayerMaxHealth { get; init; }

    public float PlayerHunger { get; init; }

    public float PlayerMaxHunger { get; init; }

    public float PlayerMagic { get; init; }

    public float PlayerMaxMagic { get; init; }

    public bool HasCamera { get; init; }

    public Vector2 CameraPrevious { get; init; }

    public Vector2 CameraCurrent { get; init; }

    public float CameraZoom { get; init; } = 1.0F;

    /// <summary>
    /// <para>Normalized time of day captured for the render thread, in [0, 1).</para>
    /// <para>供渲染线程使用的归一化一天中的时间，范围 [0, 1)。</para>
    /// </summary>
    public float TimeOfDay { get; init; }

    public long Tick { get; init; }
}
