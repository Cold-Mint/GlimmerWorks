using GlimmerWorks.Engine.Cache;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Items.Abilities;
using GlimmerWorks.Engine.TemplateExpander;
using GlimmerWorks.Engine.Vfs;

namespace GlimmerWorks.Engine;

public class AppContext
{
    private readonly HashSet<string> _readOnlyPackIds = new(StringComparer.Ordinal);

    public VirtualFileSystem VirtualFileSystem { get; } = new();

    public DataRepository DataRepository { get; } = new();

    public TomlTemplateExpander TomlTemplateExpander { get; } = new();

    public CacheManager CacheManager { get; } = new();

    public GameTick TickTask { get; } = new();

    /// <summary>
    /// <para>Game-layer item creation bridge used by engine recipes and loot tables.</para>
    /// <para>供引擎配方与战利品表使用的游戏层物品创建桥接。</para>
    /// </summary>
    public IItemFactory? ItemFactory { get; set; }

    public IProjectileDetonationService? ProjectileDetonationService { get; set; }

    public EngineConfig EngineConfig { get; protected init; } = new();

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

    protected AppContext()
    {
        VirtualFileSystem.AddFileSystemProvider(new LocalFileSystemProvider(System.AppContext.BaseDirectory));
    }
}