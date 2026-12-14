namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>
/// Shared cooldown state for item abilities. Every ability instance owns an independent
/// cooldown, keyed by the runtime ability or item object.
/// </para>
/// <para>
/// 物品能力的共享冷却状态。每个能力实例以自身运行时对象为键，拥有独立冷却。
/// </para>
/// </summary>
public sealed class AbilityCooldownService
{
    private readonly Dictionary<object, long> _readyAtTick = [];

    /// <summary>
    /// <para>Whether the ability is ready at the given tick.</para>
    /// <para>指定 Tick 下该能力是否已就绪。</para>
    /// </summary>
    public bool IsReady(object key, long currentTick)
    {
        return !_readyAtTick.TryGetValue(key, out var readyAtTick) || currentTick >= readyAtTick;
    }

    /// <summary>
    /// <para>Get the number of ticks remaining before the ability is ready.</para>
    /// <para>获取能力冷却完成前剩余的 Tick 数。</para>
    /// </summary>
    public long GetRemainingTicks(object key, long currentTick)
    {
        return _readyAtTick.TryGetValue(key, out var readyAtTick)
            ? System.Math.Max(0, readyAtTick - currentTick)
            : 0;
    }

    /// <summary>
    /// <para>
    /// Consume the ability cooldown when it is ready. Returns false when still cooling down.
    /// </para>
    /// <para>
    /// 冷却就绪时消耗该能力的冷却。仍在冷却中时返回 false。
    /// </para>
    /// </summary>
    public bool TryUse(object key, long currentTick, int cooldownTicks)
    {
        if (!IsReady(key, currentTick))
        {
            return false;
        }

        _readyAtTick[key] = currentTick + System.Math.Max(0, cooldownTicks);
        return true;
    }

    /// <summary>
    /// <para>Clear the cooldown of one ability.</para>
    /// <para>清除某个能力的冷却。</para>
    /// </summary>
    public void Reset(object key)
    {
        _readyAtTick.Remove(key);
    }

    /// <summary>
    /// <para>Clear every tracked cooldown.</para>
    /// <para>清除所有已记录的冷却。</para>
    /// </summary>
    public void Clear()
    {
        _readyAtTick.Clear();
    }
}
