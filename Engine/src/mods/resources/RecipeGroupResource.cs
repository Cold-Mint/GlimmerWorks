using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// A reusable recipe group definition. Recipes and stations reference it by
/// <see cref="GroupId"/>; the material list is used for group icons.
/// </para>
/// <para>
/// 可复用的配方组定义。配方和加工站通过 <see cref="GroupId"/> 引用它，材质列表用于
/// 配方组图标。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("recipe_group")]
public class RecipeGroupResource : Resource
{
    /// <summary>
    /// <para>
    /// The group id used by recipes and stations. Empty falls back to the resource id.
    /// </para>
    /// <para>
    /// 配方和加工站使用的组 ID。为空时回退到资源 ID。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("group_id")]
    public string GroupId { get; set; } = string.Empty;

    /// <summary>
    /// <para>Material layers used to draw this recipe group's icon, in draw order.</para>
    /// <para>用于绘制配方组图标的材质图层，按绘制顺序排列。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material_layers")]
    public List<MaterialLayer> MaterialLayerList { get; set; } = [];

    /// <summary>
    /// <para>Get the effective group id, falling back to the resource id.</para>
    /// <para>获取实际使用的组 ID，为空时回退到资源 ID。</para>
    /// </summary>
    public string GetGroupId()
    {
        return string.IsNullOrWhiteSpace(GroupId) ? ResourceId : GroupId.Trim();
    }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var layer in MaterialLayerList)
        {
            if (!string.IsNullOrEmpty(layer.Material.ResourceType) ||
                !string.IsNullOrEmpty(layer.Material.ResourceId))
            {
                layer.Material.RequesterPackId = selfPackId;
            }
        }
    }
}
