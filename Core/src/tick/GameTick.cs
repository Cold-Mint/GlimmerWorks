namespace GlimmerWorks.Core.Tick;

/// <summary>
/// <para>GameTick</para>
/// <para>游戏Tick</para>
/// </summary>
public class GameTick
{
    private Thread? _tickThread;
    private volatile bool _running;

    public Action<long, long>? OnTick { get; set; }

    public void SetTickScheduler(ITickScheduler tickScheduler)
    {
        if (_tickThread != null)
        {
            throw new InvalidOperationException("Cannot create a thread repeatedly.");
        }

        _tickThread = new Thread(() => tickScheduler.DoLoop(GetRunning, OnTickFunc))
        {
            IsBackground = true,
            Name = "GameTickThread"
        };
    }

    private void OnTickFunc(long deltaMs, long globalTick)
    {
        OnTick?.Invoke(deltaMs, globalTick);
    }

    private bool GetRunning()
    {
        return _running;
    }

    public void Start()
    {
        if (_tickThread == null)
        {
            throw new InvalidOperationException("Tick Scheduler has not been initialized.");
        }

        _running = true;
        _tickThread?.Start();
    }

    public void Stop()
    {
        if (_tickThread == null)
        {
            throw new InvalidOperationException("Tick Scheduler has not been initialized.");
        }

        _running = false;
        _tickThread?.Join();
        _tickThread = null;
    }
}