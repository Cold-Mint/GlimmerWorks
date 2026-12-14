using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.Mods;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// A faction resource. Relations describe how this faction treats other factions. Relations
/// are symmetric for lookup, so declaring a hostile relation on one side is enough.
/// </para>
/// <para>
/// 阵营资源。关系描述本阵营如何看待其他阵营。查询时会双向检查，因此只需要在任意一方
/// 声明敌对关系即可。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("faction")]
public class FactionResource : Resource
{
    /// <summary>
    /// <para>Relations toward other factions.</para>
    /// <para>对其他阵营的关系。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("relations")]
    public List<FactionRelationResource> Relations { get; set; } = [];

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var relation in Relations)
        {
            if (!string.IsNullOrEmpty(relation.Faction.ResourceType) ||
                !string.IsNullOrEmpty(relation.Faction.ResourceId))
            {
                relation.Faction.RequesterPackId = selfPackId;
                if (string.IsNullOrEmpty(relation.Faction.ResourceType))
                {
                    relation.Faction.ResourceType = "faction";
                }
            }
        }
    }
}

/// <summary>
/// <para>One declared relationship from a faction to another faction.</para>
/// <para>一个阵营对另一个阵营声明的单条关系。</para>
/// </summary>
[UsedImplicitly]
public class FactionRelationResource
{
    /// <summary>
    /// <para>The target faction.</para>
    /// <para>目标阵营。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("faction")]
    public ResourceRef Faction { get; set; } = new();

    /// <summary>
    /// <para>
    /// Relationship stance: <c>friendly</c>, <c>hostile</c> or <c>neutral</c>.
    /// </para>
    /// <para>
    /// 关系立场：<c>friendly</c>（友好）、<c>hostile</c>（敌对）或 <c>neutral</c>（中立）。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("stance")]
    public string Stance { get; set; } = "neutral";
}
