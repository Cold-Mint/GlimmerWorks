using GlimmerWorks.Core.Archive;
using GlimmerWorks.Core.Configuration;
using GlimmerWorks.Core.Mods.Packs;
using GlimmerWorks.Core.Tick;
using GlimmerWorks.Core.Vfs;
using GlimmerWorks.Core.Vfs.Providers;
using GlimmerWorks.Core.Workers;
using GlimmerWorks.Core.World.Biomes;

namespace GlimmerWorks.Core.Contexts;

/// <summary>
/// <para>AppContext</para>
/// <para>应用上下文</para>
/// </summary>
public class AppContext
{
    public VirtualFileSystem VirtualFileSystem { get; } = new();

    public Config Config { get; } = new();

    public ArchiveManager ArchiveManager { get; }

    public DataRepository DataRepository { get; }

    public DataPackManager DataPackManager { get; }

    public BackgroundTaskWorker BackgroundTaskWorker { get; } = new();

    public GameTick GameTick { get; set; } = new();

    public BiomeDecoratorManager BiomeDecoratorManager { get; }

    public AppContext()
    {
        VirtualFileSystem.AddFileSystemProvider(new LocalFileSystemProvider(System.AppContext.BaseDirectory));
        DataRepository = new DataRepository(this);
        ArchiveManager = new ArchiveManager(this);
        DataPackManager = new DataPackManager(this);
        BiomeDecoratorManager = new BiomeDecoratorManager(this);
    }
}