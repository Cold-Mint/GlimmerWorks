using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>PlayerComponent</para>
/// <para>玩家角色的移动参数与状态。</para>
/// </summary>
public struct PlayerComponent : IComponent
{
    public float MoveSpeed { get; set; }

    public float JumpSpeed { get; set; }

    public float Gravity { get; set; }

    public float MaxFallSpeed { get; set; }

    /// <summary>
    /// <para>The collision body size in pixels.</para>
    /// <para>碰撞体尺寸（像素）。</para>
    /// </summary>
    public Size BodySize { get; set; }

    /// <summary>
    /// <para>Whether the player is standing on solid ground.</para>
    /// <para>玩家是否站在实心地面上。</para>
    /// </summary>
    public bool Grounded { get; set; }

    public PlayerComponent()
    {
        MoveSpeed = 220.0F;
        JumpSpeed = 430.0F;
        Gravity = 1200.0F;
        MaxFallSpeed = 900.0F;
        BodySize = new Size(12, 28);
        Grounded = false;
    }
}
