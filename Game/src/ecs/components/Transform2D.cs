using System.Numerics;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>Transform2D</para>
/// <para>世界空间中的二维变换。坐标单位为像素，Y 轴向上。</para>
/// </summary>
public struct Transform2D : IComponent
{
    /// <summary>
    /// <para>The current simulation position.</para>
    /// <para>当前模拟位置。</para>
    /// </summary>
    public Vector2 Position { get; set; }

    /// <summary>
    /// <para>The position at the start of the current tick, used for render interpolation.</para>
    /// <para>当前 Tick 开始时的位置，用于渲染插值。</para>
    /// </summary>
    public Vector2 PreviousPosition { get; set; }

    /// <summary>
    /// <para>Interpolate between the previous and current simulation positions.</para>
    /// <para>在上一 Tick 与当前 Tick 的位置之间插值。</para>
    /// </summary>
    public readonly Vector2 Interpolate(float alpha)
    {
        return Vector2.Lerp(PreviousPosition, Position, alpha);
    }
}
