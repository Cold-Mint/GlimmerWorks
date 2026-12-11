using GlimmerWorks.Engine.Mods;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>A portable snapshot of a creature stored inside a capsule item.</para>
/// <para>保存在胶囊物品中的可携带生物快照。</para>
/// </summary>
public sealed class CapturedCreatureData
{
    /// <summary>
    /// <para>The entity definition used to rebuild the creature.</para>
    /// <para>用于重建生物的实体定义。</para>
    /// </summary>
    public ResourceRef Definition { get; init; } = new();

    /// <summary>
    /// <para>Installed part resources keyed by slot path.</para>
    /// <para>按插槽路径保存的已安装部件资源。</para>
    /// </summary>
    public List<CapturedPartInstallation> Parts { get; } = [];
}

/// <summary>
/// <para>One installed part inside a captured creature.</para>
/// <para>被捕获生物中的一个已安装部件。</para>
/// </summary>
public sealed class CapturedPartInstallation
{
    /// <summary>
    /// <para>Stable slot path such as <c>body/leg_left</c>.</para>
    /// <para>稳定的插槽路径，例如 <c>body/leg_left</c>。</para>
    /// </summary>
    public string SlotPath { get; init; } = string.Empty;

    /// <summary>
    /// <para>The installed part resource.</para>
    /// <para>安装在该插槽中的部件资源。</para>
    /// </summary>
    public ResourceRef Part { get; init; } = new();
}
