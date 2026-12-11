using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Items;

namespace GlimmerWorks.Game.Ui.Tools;

/// <summary>
/// <para>
/// Context shared by the tabs of one tool-window session. Station tabs use it to know
/// which placed station and storage they are editing.
/// </para>
/// <para>
/// 一次工具窗口会话中各个标签页共享的上下文。站台标签页通过它知道当前编辑的
/// 已放置站台和存储。
/// </para>
/// </summary>
public sealed class ToolWindowContext
{
    public StationResource? Station { get; init; }

    public TileVector StationTile { get; init; }

    public StationStorage? Storage { get; init; }

    public bool IsCreatureEditor => Station?.IsCreatureEditor == true;
}
