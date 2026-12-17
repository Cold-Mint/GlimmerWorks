namespace GlimmerWorks.Visual.World;

/// <summary>
/// <para>
/// Helpers for normalized time-of-day windows. A window may wrap past midnight, so
/// <c>0.75</c> to <c>0.25</c> represents night.
/// </para>
/// <para>
/// 归一化时间段辅助方法。时间段可以跨过午夜，因此 <c>0.75</c> 到 <c>0.25</c> 表示夜晚。
/// </para>
/// </summary>
public static class TimeOfDayWindow
{
    /// <summary>
    /// <para>
    /// Whether a normalized time is inside the window. A window spanning the full day
    /// (for example 0 to 1) always matches.
    /// </para>
    /// <para>
    /// 归一化时间是否位于时间段内。覆盖全天的窗口（例如 0 到 1）始终匹配。
    /// </para>
    /// </summary>
    public static bool Contains(float timeOfDay, float startTime, float endTime)
    {
        var start = Math.Clamp(startTime, 0.0F, 1.0F);
        var end = Math.Clamp(endTime, 0.0F, 1.0F);
        if (end - start >= 1.0F - 0.0001F)
        {
            return true;
        }

        var time = Normalize(timeOfDay);
        return start <= end
            ? time >= start && time <= end
            : time >= start || time <= end;
    }

    /// <summary>
    /// <para>Normalize a time value into [0, 1).</para>
    /// <para>把时间值归一化到 [0, 1)。</para>
    /// </summary>
    public static float Normalize(float time)
    {
        var normalized = time % 1.0F;
        return normalized < 0.0F ? normalized + 1.0F : normalized;
    }
}
