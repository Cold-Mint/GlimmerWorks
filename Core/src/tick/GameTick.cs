using GlimmerWorks.Core.Sessions.Messages;
using GlimmerWorks.Core.Sessions.Messages.Client.Archive;
using GlimmerWorks.Core.Sessions.ServerSessionChannel;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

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

    private readonly AppContext _appContext;

    internal GameTick(AppContext appContext)
    {
        _appContext = appContext;
    }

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
        //Process messages after each tick.
        //每tick结束后处理消息。
        var serverSessionChannel = _appContext.ServerSessionChannel;
        if (serverSessionChannel == null)
        {
            return;
        }
        ProcessMessages(serverSessionChannel);
    }

    /// <summary>
    /// <para>ProcessMessages</para>
    /// <para>处理多条消息</para>
    /// </summary>
    /// <param name="serverSessionChannel"></param>
    private void ProcessMessages(IServerSessionChannel serverSessionChannel)
    {
        while (serverSessionChannel.Transport.TryReceive(out var message))
        {
            if (message == null)
            {
                continue;
            }

            ProcessMessage(message);
        }
    }

    /// <summary>
    /// <para>ProcessMessage</para>
    /// <para>处理单条消息</para>
    /// </summary>
    /// <param name="message"></param>
    private void ProcessMessage(ISessionMessage message)
    {
        switch (message)
        {
            case CreateArchiveMessage createArchiveMessage:
                var archiveManifest = createArchiveMessage.ArchiveManifest;
                if (archiveManifest != null)
                {
                    _appContext.ArchiveManager.CreateArchive(archiveManifest);
                }

                break;
            case ListArchiveMessage:
                break;
        }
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