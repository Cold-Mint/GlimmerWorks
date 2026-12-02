using System.Numerics;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>CameraFollowComponent</para>
/// <para>让相机平滑跟随另一个实体。</para>
/// </summary>
public struct CameraFollowComponent : IComponent
{
    /// <summary>
    /// <para>The entity the camera follows.</para>
    /// <para>相机跟随的目标实体。</para>
    /// </summary>
    public Entity Target { get; set; }

    /// <summary>
    /// <para>Offset added to the target position.</para>
    /// <para>叠加在目标位置上的偏移。</para>
    /// </summary>
    public Vector2 Offset { get; set; }

    /// <summary>
    /// <para>Follow smoothing. 0 means the camera snaps to the target.</para>
    /// <para>跟随平滑系数；0 表示直接贴住目标。</para>
    /// </summary>
    public float Smoothing { get; set; }
}
