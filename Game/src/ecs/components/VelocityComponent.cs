using System.Numerics;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>VelocityComponent</para>
/// <para>世界空间中的速度，单位为像素/秒。</para>
/// </summary>
public struct VelocityComponent : IComponent
{
    public Vector2 Value { get; set; }
}
