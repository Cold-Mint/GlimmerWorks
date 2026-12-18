using GlimmerWorks.Core.Cache;
using GlimmerWorks.Core.Configuration;
using GlimmerWorks.Core.Items;
using GlimmerWorks.Core.Saves;
using GlimmerWorks.Core.Vfs;
using GlimmerWorks.Core.Vfs.Providers;
using GlimmerWorks.Core.World.Runtime;

namespace GlimmerWorks.Core;

public class AppContext
{
    private readonly HashSet<string> _readOnlyPackIds = new(StringComparer.Ordinal);

    public VirtualFileSystem VirtualFileSystem { get; } = new();

    public DataRepository DataRepository { get; } = new();


    public CacheManager CacheManager { get; } = new();
    
    public SaveManager SaveManager { get; } = new();

    public GameTick TickTask { get; } = new();

    /// <summary>
    /// <para>Game-layer item creation bridge used by engine recipes and loot tables.</para>
    /// <para>供引擎配方与战利品表使用的游戏层物品创建桥接。</para>
    /// </summary>
    public ItemFactory ItemFactory { get; } = new();


    public Config Config { get; protected init; } = new();

    /// <summary>
    /// <para>Mark a pack as read-only. Built-in packs are read-only.</para>
    /// <para>将某个包标记为只读。内置包均为只读。</para>
    /// </summary>
    /// <param name="packId"></param>
    public void MarkPackReadOnly(string packId)
    {
        if (!string.IsNullOrWhiteSpace(packId))
        {
            _readOnlyPackIds.Add(packId);
        }
    }

    /// <summary>
    /// <para>IsPackReadOnly</para>
    /// <para>判断某个包是否为只读包</para>
    /// </summary>
    /// <param name="packId"></param>
    /// <returns></returns>
    public bool IsPackReadOnly(string packId)
    {
        return _readOnlyPackIds.Contains(packId);
    }

    public AppContext()
    {
        VirtualFileSystem.AddFileSystemProvider(new LocalFileSystemProvider(System.AppContext.BaseDirectory));
    }
}