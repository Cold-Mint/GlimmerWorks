using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Ui.Tools;

/// <summary>
/// <para>Static icon material lists for tool-window pages that are not recipe groups.</para>
/// <para>非配方组的工具窗口页面所使用的静态图标材质列表。</para>
/// </summary>
public static class PageIcons
{
    private const string GamePackId = "glimmerworks";

    public static IReadOnlyList<MaterialLayer> Backpack { get; } = [Create("backpack")];

    public static IReadOnlyList<MaterialLayer> Storage { get; } = [Create("chest")];

    public static IReadOnlyList<MaterialLayer> Refactor { get; } = [Create("refactor_table")];

    public static IReadOnlyList<MaterialLayer> NameEditor { get; } = [Create("item_name_station")];

    public static IReadOnlyList<MaterialLayer> Hardness { get; } = [Create("hardness_station")];

    private static MaterialLayer Create(string materialId)
    {
        return new MaterialLayer
        {
            Material = new ResourceRef
            {
                RequesterPackId = GamePackId,
                TargetPackId = GamePackId,
                ResourceType = ResourceType.Material,
                ResourceId = materialId
            }
        };
    }
}
