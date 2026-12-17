using Myra.Graphics2D.UI;

namespace GlimmerWorks.Visual.Widgets;

/// <summary>
/// <para>A full-screen layout panel that lets input fall through to the game when no child is hit.</para>
/// <para>全屏布局面板；没有命中子控件时，把输入透传给游戏世界。</para>
/// </summary>
public sealed class PassthroughPanel : Panel
{
    public override bool InputFallsThrough(System.Drawing.Point localPos)
    {
        return true;
    }
}
