using GlimmerWorks.Core.Tick;

namespace GlimmerWorks.CoreTests;

/// <summary>
/// <para>模拟Tick</para>
/// </summary>
public class TestTickScheduler : ITickScheduler
{
    private long _simulateTick;


    public long SimulateTick => Interlocked.Read(ref _simulateTick);
    

    public void DoLoop(Func<bool> getRunning)
    {
    }

    public void DoLoop(Func<bool> getRunning, Action<long, long> onTick)
    {
        while (getRunning.Invoke())
        {
            var tick = Interlocked.Increment(ref _simulateTick);
            onTick?.Invoke(0, tick);
        }
    }

    public float GetInterpolationAlpha()
    {
        return 0.0F;
    }
}