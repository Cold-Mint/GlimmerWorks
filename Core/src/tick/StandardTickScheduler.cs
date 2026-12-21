using System.Diagnostics;

namespace GlimmerWorks.Core.Tick;

public class StandardTickScheduler : ITickScheduler
{
    private readonly double _targetFrameMs;
    private long _lastTickStartTimestamp;

    public StandardTickScheduler(int ticksPerSecond)
    {
        if (ticksPerSecond <= 0)
        {
            //If the user sets an invalid value, write it as 25Tick.
            //如果用户设置了非法值，那么写为25Tick。
            ticksPerSecond = 25;
        }

        _targetFrameMs = 1000.0 / ticksPerSecond;
    }

    public void DoLoop(Func<bool> getRunning, Action<long, long> onTick)
    {
        var stopwatch = Stopwatch.StartNew();
        var lastMs = stopwatch.ElapsedMilliseconds;
        long globalTick = 0;
        while (getRunning.Invoke())
        {
            globalTick++;
            var nowMs = stopwatch.ElapsedMilliseconds;
            //The actual interval from the beginning of the previous frame to the beginning of this frame.
            //上一帧开始到这一帧开始的实际间隔。
            var deltaMs = nowMs - lastMs;
            lastMs = nowMs;
            Interlocked.Exchange(ref _lastTickStartTimestamp, Stopwatch.GetTimestamp());
            onTick.Invoke(deltaMs, globalTick);
            //"computeMs" represents the duration of time that "OnTick" spent on the calculation.
            //computeMs是OnTick花费计算了多长时间。
            var computeMs = stopwatch.ElapsedMilliseconds - nowMs;
            var sleepMs = _targetFrameMs - computeMs;
            if (sleepMs <= 0)
            {
                //Frame timeout: Do not wait. Proceed directly to the next frame.
                //帧超时：不等待。直接下一帧。
                continue;
            }

            if (sleepMs < 1)
            {
                //If the next frame is coming in less than 1 millisecond, then spin and wait here until the time is up.
                //如果还有不到1毫秒就下一帧，那么在这里自旋等待。直到到时间。
                var until = stopwatch.ElapsedTicks + (long)(sleepMs / 1000.0 * Stopwatch.Frequency);
                while (stopwatch.ElapsedTicks < until)
                {
                    Thread.SpinWait(10);
                }
            }
            else
            {
                Thread.Sleep((int)sleepMs);
            }
        }
    }

    public float GetInterpolationAlpha()
    {
        var lastTickStart = Interlocked.Read(ref _lastTickStartTimestamp);
        if (lastTickStart == 0)
        {
            return 0.0F;
        }

        if (_targetFrameMs <= 0.0)
        {
            return 0.0F;
        }

        var elapsedMs = Stopwatch.GetElapsedTime(lastTickStart).TotalMilliseconds;
        return System.Math.Clamp((float)(elapsedMs / _targetFrameMs), 0.0F, 1.0F);
    }
}