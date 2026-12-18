using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Mods;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources.Entity;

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
    
}
