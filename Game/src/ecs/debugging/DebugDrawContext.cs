using System.Numerics;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Game.Graphics.Rendering;

namespace GlimmerWorks.Game.Ecs.Debugging;

/// <summary>
/// <para>DebugDrawContext</para>
/// <para>调试选项在单帧内使用的上下文。</para>
/// </summary>
public sealed class DebugDrawContext
{
    public required GameAppContext AppContext { get; init; }

    public required WorldContext World { get; init; }

    public required Renderer2D Renderer { get; init; }

    /// <summary>
    /// <para>Player world position, or <c>null</c> when no player exists.</para>
    /// <para>玩家世界坐标；没有玩家时为 <c>null</c>。</para>
    /// </summary>
    public Vector2? PlayerPosition { get; init; }

    /// <summary>
    /// <para>Player collision body size, used by collision-box debugging.</para>
    /// <para>玩家碰撞体尺寸，用于碰撞箱调试显示。</para>
    /// </summary>
    public Size PlayerBodySize { get; init; }

    public float FramesPerSecond { get; init; }

    /// <summary>
    /// <para>Text lines collected by options for the debug panel.</para>
    /// <para>调试选项收集的文本行。</para>
    /// </summary>
    public List<string> Lines { get; } = [];

    /// <summary>
    /// <para>Optional text shown below the chunk loading map.</para>
    /// <para>显示在区块加载图下方的可选文本。</para>
    /// </summary>
    public string? FooterText { get; set; }
}
