using GlimmerWorks.Core.Math;

namespace GlimmerWorks.Core.World.Ecs.components;

/// <summary>
/// <para>Position component</para>
/// <para>位置组件</para>
/// </summary>
public struct PositionComponent : IComponent
{
    /// <summary>
    /// <para>Position</para>
    /// <para>位置</para>
    /// </summary>
    public TileVector Position { get; set; }
}