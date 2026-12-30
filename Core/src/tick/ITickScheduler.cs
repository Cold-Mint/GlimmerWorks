namespace GlimmerWorks.Core.Tick;

/// <summary>
/// <para>ITickScheduler</para>
/// <para>Tick调度器</para>
/// </summary>
public interface ITickScheduler
{
    void DoLoop(Func<bool> getRunning, Action<long, long> onTick);

    /// <summary>
    /// <para>
    /// Fraction of the current tick interval that has elapsed since the last tick started.
    /// The render thread uses it to interpolate between previous and current simulation state.
    /// </para>
    /// <para>
    /// 距离上一次 Tick 开始已经过去的时间占 Tick 间隔的比例。
    /// 渲染线程用它在上一次和当前模拟状态之间插值。
    /// </para>
    /// </summary>
    public float GetInterpolationAlpha();
}