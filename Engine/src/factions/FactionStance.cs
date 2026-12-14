namespace GlimmerWorks.Engine.Factions;

/// <summary>
/// <para>Aggregated relationship between two creatures or two factions.</para>
/// <para>两个生物或两个阵营之间的聚合关系。</para>
/// </summary>
public enum FactionStance
{
    /// <summary>
    /// <para>Neither friendly nor hostile.</para>
    /// <para>既不友好也不敌对。</para>
    /// </summary>
    Neutral,

    /// <summary>
    /// <para>Friendly factions do not damage each other when friendly fire is disabled.</para>
    /// <para>关闭友伤时，友好阵营不会互相伤害。</para>
    /// </summary>
    Friendly,

    /// <summary>
    /// <para>Hostile factions may attack each other.</para>
    /// <para>敌对阵营可以互相攻击。</para>
    /// </summary>
    Hostile
}
