using GlimmerWorks.Shared;
using GlimmerWorks.Shared.Cache;
using GlimmerWorks.Shared.Extensions;
using GlimmerWorks.Shared.Log;
using GlimmerWorks.Shared.Vfs;
using GlimmerWorks.Shared.Vfs.Providers;
using GlimmerWorks.Visual.Configs;
using GlimmerWorks.Visual.Mods;

namespace GlimmerWorks.Visual;

public class GameContext
{
    public VirtualFileSystem VirtualFileSystem { get; } = new();

    public CacheManager CacheManager { get; } = new();

    public GameConfig GameConfig { get; } = new();

    public DataRepository DataRepository { get; } = new();

    public LocalizationManager LocalizationManager { get; } = new();

    public AssetsPackManager AssetsPackManager { get; }

    public GameContext()
    {
        VirtualFileSystem.AddFileSystemProvider(new LocalFileSystemProvider(AppContext.BaseDirectory));
        CacheManager.VirtualFileSystem = VirtualFileSystem;
        AssetsPackManager = new AssetsPackManager(VirtualFileSystem, DataRepository);
        AssetsPackManager.ScanAssetsPaster();
        //Load configuration.
        //加载配置。
        var gameConfig = VirtualFileSystem.ReadToml<GameConfig>(new VirtualPath(SharedConstant.ConfigFileName));
        if (gameConfig != null)
        {
            GameConfig = gameConfig;
        }

        AssetsPackManager.ScanAndLoad(new VirtualPath(GameConfig.BuiltInAssetsPackPath.SplitPath()));

        ApplyConfig();
    }

    /// <summary>
    /// <para>ApplyConfig</para>
    /// <para>应用配置</para>
    /// </summary>
    public void ApplyConfig()
    {
        LogCat.LogLevelMask = GameConfig.LogLevelMask;
        CacheManager.CachePath = GameConfig.CachePath;
        DataRepository.ScanResourceType(GameConfig.AssemblyWhiteList);
    }
}