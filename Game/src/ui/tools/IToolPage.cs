using GlimmerWorks.Engine.Mods.Resources;
using Myra.Graphics2D.UI;

namespace GlimmerWorks.Game.Ui.Tools;

/// <summary>
/// <para>
/// One page shown in the right side of the tool window. Systems implement this interface
/// instead of creating their own full-screen overlays.
/// </para>
/// <para>
/// 工具窗口右侧显示的一个页面。各系统实现这个接口，而不是各自构建全屏 Overlay。
/// </para>
/// </summary>
public interface IToolPage
{
    /// <summary>
    /// <para>Stable page identifier used by <c>ToolWindow.Open</c>.</para>
    /// <para>稳定的页面标识，供 <c>ToolWindow.Open</c> 使用。</para>
    /// </summary>
    string Id { get; }

    /// <summary>
    /// <para>Short title shown in the left tab strip.</para>
    /// <para>显示在左侧标签栏中的短标题。</para>
    /// </summary>
    string Title { get; }

    /// <summary>
    /// <para>Sort order in the left tab strip. Smaller values appear first.</para>
    /// <para>左侧标签栏中的排序，数值越小越靠前。</para>
    /// </summary>
    int Order { get; }

    /// <summary>
    /// <para>The page content shown on the right side.</para>
    /// <para>右侧显示的页面内容。</para>
    /// </summary>
    Widget Content { get; }

    /// <summary>
    /// <para>Material layers used to draw this page's tab icon. Empty means text only.</para>
    /// <para>用于绘制该页面标签图标的材质图层。为空时只显示文字。</para>
    /// </summary>
    IReadOnlyList<MaterialLayer> IconMaterialLayers => [];

    /// <summary>
    /// <para>Title shown in the window header. Defaults to <see cref="Title"/>.</para>
    /// <para>窗口标题栏显示的标题。默认使用 <see cref="Title"/>。</para>
    /// </summary>
    string GetTitle(ToolWindowContext? context) => Title;

    /// <summary>
    /// <para>Whether this page is available for the current context.</para>
    /// <para>该页面在当前上下文中是否可用。</para>
    /// </summary>
    bool IsAvailable(ToolWindowContext? context) => true;

    /// <summary>
    /// <para>Called when the tool window context changes.</para>
    /// <para>工具窗口上下文变化时调用。</para>
    /// </summary>
    void OnContextChanged(ToolWindowContext? context)
    {
    }

    /// <summary>
    /// <para>When creating, you need to create a window instance within this function.</para>
    /// <para>当创建的时候，你需要在这个函数内创建窗口实例。</para>
    /// </summary>
    void OnCreate()
    {
        
    }

    /// <summary>
    /// <para>Called when this page becomes the active page.</para>
    /// <para>该页面变为当前页时调用。</para>
    /// </summary>
    void OnShown()
    {
    }

    /// <summary>
    /// <para>Called when this page stops being the active page.</para>
    /// <para>该页面不再作为当前页时调用。</para>
    /// </summary>
    void OnHidden()
    {
    }

    /// <summary>
    /// <para>Called once per frame while this page is active.</para>
    /// <para>页面激活时每帧调用一次。</para>
    /// </summary>
    void Update()
    {
    }
}
