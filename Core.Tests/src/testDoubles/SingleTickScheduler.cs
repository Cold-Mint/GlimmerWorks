using GlimmerWorks.Core.Tick;

namespace GlimmerWorks.CoreTests.TestDoubles;

/// <summary>
/// <para>Tick scheduler that processes exactly one tick after being started</para>
/// <para>启动后只处理一次 Tick 的调度器</para>
/// </summary>
internal class SingleTickScheduler : ITickScheduler
{
    public void DoLoop(Func<bool> getRunning, Action<long, long> onTick)
    {
        if (getRunning.Invoke())
        {
            onTick.Invoke(0, 1);
        }

        while (getRunning.Invoke())
        {
            Thread.Sleep(1);
        }
    }

    public float GetInterpolationAlpha()
    {
        return 0.0F;
    }
}