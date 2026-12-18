using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources.Entity;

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