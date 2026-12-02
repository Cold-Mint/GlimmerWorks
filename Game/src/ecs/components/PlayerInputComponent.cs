using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>PlayerInputComponent</para>
/// <para>玩家本帧的输入状态。由输入系统写入，由移动系统消费。</para>
/// </summary>
public struct PlayerInputComponent : IComponent
{
    /// <summary>
    /// <para>Horizontal input in the range [-1, 1].</para>
    /// <para>水平输入，范围 [-1, 1]。</para>
    /// </summary>
    public float MoveAxis { get; set; }

    /// <summary>
    /// <para>Whether a jump was requested this tick.</para>
    /// <para>本 Tick 是否请求了跳跃。</para>
    /// </summary>
    public bool JumpRequested { get; set; }
}
