namespace GlimmerWorks.Core.World.Entities;

/// <summary>
/// <para>Bitmask of surfaces a projectile can stick to on impact.</para>
/// <para>抛射体命中时可以黏附的表面位掩码。</para>
/// </summary>
[Flags]
public enum StickyTarget
{
    /// <summary>
    /// <para>The projectile does not stick.</para>
    /// <para>抛射体不黏附。</para>
    /// </summary>
    None = 0,

    /// <summary>
    /// <para>The projectile sticks to solid wall tiles.</para>
    /// <para>抛射体黏附在实体墙壁瓦片上。</para>
    /// </summary>
    Wall = 1,

    /// <summary>
    /// <para>The projectile sticks to creatures/entities.</para>
    /// <para>抛射体黏附在生物/实体上。</para>
    /// </summary>
    Entity = 2
}
