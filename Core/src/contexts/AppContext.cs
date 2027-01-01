using GlimmerWorks.Core.Archive;
using GlimmerWorks.Core.Cache;
using GlimmerWorks.Core.Configuration;
using GlimmerWorks.Core.Mods.Packs;
using GlimmerWorks.Core.Sessions;
using GlimmerWorks.Core.Sessions.Certification;
using GlimmerWorks.Core.Sessions.ServerSessionChannel;
using GlimmerWorks.Core.Tick;
using GlimmerWorks.Core.Workers;
using GlimmerWorks.Core.World.Biomes;
using GlimmerWorks.Shared;
using GlimmerWorks.Shared.Vfs;
using GlimmerWorks.Shared.Vfs.Providers;

namespace GlimmerWorks.Core.Contexts;

/// <summary>
/// <para>AppContext</para>
/// <para>应用上下文</para>
/// </summary>
public class AppContext
{
    public VirtualFileSystem VirtualFileSystem { get; } = new();

    private Config _config = new();

    public CacheManager CacheManager { get; } = new();

    internal Config Config => _config;

    protected readonly VirtualPath ConfigPath = new(Constant.ConfigFileName);

    internal ArchiveManager ArchiveManager { get; }

    internal CertificationHandlerManager CertificationHandlerManager { get; }

    internal ServerSessionManager ServerSessionManager { get; }

    internal SessionMessageHandlerManager SessionMessageHandlerManager { get; }

    internal IServerSessionChannel? ServerSessionChannel { get; }

    internal DataRepository DataRepository { get; }

    internal DataPackManager DataPackManager { get; }

    internal BackgroundTaskWorker BackgroundTaskWorker { get; } = new();

    internal GameTick GameTick { get; set; }

    internal BiomeDecoratorManager BiomeDecoratorManager { get; }

    public AppContext(IServerSessionChannel? serverSessionChannel = null)
    {
        ServerSessionChannel = serverSessionChannel;
        VirtualFileSystem.AddFileSystemProvider(new LocalFileSystemProvider(System.AppContext.BaseDirectory));
        ReloadConfig();
        GameTick = new GameTick(this);
        CertificationHandlerManager = new CertificationHandlerManager(this);
        ServerSessionManager = new ServerSessionManager(this);
        SessionMessageHandlerManager = new SessionMessageHandlerManager(this);
        DataRepository = new DataRepository(_config.AssemblyWhiteList);
        ArchiveManager = new ArchiveManager(this);
        DataPackManager = new DataPackManager(this);
        BiomeDecoratorManager = new BiomeDecoratorManager(this);
    }

    /// <summary>
    /// <para>ReloadConfig</para>
    /// <para>重载配置</para>
    /// </summary>
    public void ReloadConfig()
    {
        var loadedConfig = VirtualFileSystem.ReadToml<Config>(ConfigPath);
        if (loadedConfig != null)
        {
            _config = loadedConfig;
        }
    }
}