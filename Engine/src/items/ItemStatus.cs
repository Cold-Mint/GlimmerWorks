namespace GlimmerWorks.Engine.Items;

public class ItemStatus
{
    /// <summary>
    /// <para>Count</para>
    /// <para>物品的数量</para>
    /// </summary>
    public int Count { get; set; }

    /// <summary>
    /// <para>Current durability.</para>
    /// <para>当前耐久度。</para>
    /// </summary>
    public float Durability { get; set; }

    /// <summary>
    /// <para>The global tick when durability was last updated.</para>
    /// <para>上次更新耐久度时的全局 Tick。</para>
    /// </summary>
    public long DurabilityUpdatedTick { get; set; } = -1;
}