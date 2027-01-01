namespace GlimmerWorks.Visual;

/// <summary>
/// <para>Game</para>
/// <para>游戏</para>
/// </summary>
public class Game : IDisposable
{
    private readonly GameWindow _window;
    private bool _disposed;

    public Game(GameContext context)
    {
        _window = new GameWindow();
        _window.Init(context.GameConfig.Window);
    }


    /// <summary>
    /// <para>Run the main loop.</para>
    /// <para>运行主循环。</para>
    /// </summary>
    public void Run()
    {
        if (!_window.Initialized)
        {
            throw new InvalidOperationException("Window not initialized");
        }
        
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        if (disposing)
        {
            _window.Dispose();
        }

        _disposed = true;
    }
}