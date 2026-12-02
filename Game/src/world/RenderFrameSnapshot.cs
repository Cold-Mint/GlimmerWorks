using System.Numerics;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.World;

/// <summary>
/// <para>RenderFrameSnapshot</para>
/// <para>由 Tick 线程发布、渲染线程只读的一帧插值快照。</para>
/// </summary>
public readonly record struct RenderTransform(Vector2 Previous, Vector2 Current)
{
    public Vector2 Interpolate(float alpha)
    {
        return Vector2.Lerp(Previous, Current, alpha);
    }
}

public sealed class RenderFrameSnapshot
{
    public static RenderFrameSnapshot Empty { get; } = new();

    /// <summary>
    /// <para>Interpolated transforms of every renderable sprite entity.</para>
    /// <para>所有可渲染精灵实体的插值变换。</para>
    /// </summary>
    public IReadOnlyDictionary<Entity, RenderTransform> Transforms { get; init; } =
        new Dictionary<Entity, RenderTransform>();

    public bool HasPlayer { get; init; }

    public Entity PlayerEntity { get; init; }

    public Vector2 PlayerPrevious { get; init; }

    public Vector2 PlayerCurrent { get; init; }

    public bool HasCamera { get; init; }

    public Vector2 CameraPrevious { get; init; }

    public Vector2 CameraCurrent { get; init; }

    public float CameraZoom { get; init; } = 1.0F;

    public long Tick { get; init; }
}
