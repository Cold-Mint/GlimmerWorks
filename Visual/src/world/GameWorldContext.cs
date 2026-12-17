using System.Numerics;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World;
using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Visual.Audio;
using GlimmerWorks.Visual.Ecs.systems;
using GlimmerWorks.Visual.Items;
using GlimmerWorks.Visual.Particles;
using GlimmerWorks.Visual.Ui;
using GlimmerWorks.Visual.World.Lighting;

namespace GlimmerWorks.Visual.World;

/// <summary>
/// <para>GameWorldContext</para>
/// <para>游戏层世界上下文，额外持有跨 Tick/渲染线程的渲染快照。</para>
/// </summary>
public sealed class GameWorldContext(
    WorldSettings worldSettings,
    GameAppContext appContext,
    DimensionResource dimensionResource)
    : WorldContext(worldSettings, appContext, dimensionResource)
{
    public RenderSnapshotState RenderSnapshot { get; } = new();

    /// <summary>
    /// <para>World-space visual particle simulation.</para>
    /// <para>世界空间视觉粒子模拟。</para>
    /// </summary>
    public ParticleSimulation Particles { get; } = new(appContext);

    /// <summary>
    /// <para>Current screen-shake amplitude in screen pixels.</para>
    /// <para>当前屏幕震动幅度（屏幕像素）。</para>
    /// </summary>
    public ScreenShakeState ScreenShake { get; } = new();

    /// <summary>
    /// <para>Latest circuit state used by tile rendering and debug overlays.</para>
    /// <para>瓦片渲染与调试覆盖层使用的最近电路状态。</para>
    /// </summary>
    public CircuitVisualState CircuitVisual { get; } = new();

    private long _GlobalTick;

    /// <summary>
    /// <para>The latest simulation tick, used by time-based item durability.</para>
    /// <para>最近的模拟 Tick，用于物品的时间耐久损耗。</para>
    /// </summary>
    public long GlobalTick => Volatile.Read(ref _GlobalTick);

    internal void SetGlobalTick(long tick)
    {
        Volatile.Write(ref _GlobalTick, tick);
    }

    /// <summary>
    /// <para>The latest light map published by the tick thread.</para>
    /// <para>Tick 线程发布的最新光照图。</para>
    /// </summary>
    public LightingState Lighting { get; } = new();

    /// <summary>
    /// <para>Normalized world time in [0, 1). 0 is midnight and 0.5 is noon.</para>
    /// <para>归一化的世界时间，范围 [0, 1)。0 为午夜，0.5 为中午。</para>
    /// </summary>
    public float TimeOfDay { get; set; } = -1.0F;

    /// <summary>
    /// <para>The orientation used by the next tile placement.</para>
    /// <para>下一次放置瓦片使用的方向。</para>
    /// </summary>
    public TileRotation PlacementRotation { get; set; } = TileRotation.Deg0;

    private int _signalLayerVisible;
    private int _circuitLayerVisible;

    /// <summary>
    /// <para>Whether the signal/automation overlay layer should be drawn and targeted.</para>
    /// <para>是否绘制并允许交互信号/自动化覆盖层。</para>
    /// </summary>
    public bool SignalLayerVisible => Volatile.Read(ref _signalLayerVisible) != 0;

    /// <summary>
    /// <para>Whether the power/electric circuit overlay layer should be drawn and targeted.</para>
    /// <para>是否绘制并允许交互电力/电路覆盖层。</para>
    /// </summary>
    public bool CircuitLayerVisible => Volatile.Read(ref _circuitLayerVisible) != 0;

    /// <summary>
    /// <para>Update the signal layer visibility from the currently held item.</para>
    /// <para>根据当前手持物品更新信号层可见性。</para>
    /// </summary>
    internal void SetSignalLayerVisible(bool visible)
    {
        Volatile.Write(ref _signalLayerVisible, visible ? 1 : 0);
    }

    /// <summary>
    /// <para>Update the circuit layer visibility from the currently held item.</para>
    /// <para>根据当前手持物品更新电路层可见性。</para>
    /// </summary>
    internal void SetCircuitLayerVisible(bool visible)
    {
        Volatile.Write(ref _circuitLayerVisible, visible ? 1 : 0);
    }

    /// <summary>
    /// <para>The shared tool window used by backpack, crafting stations and the creature editor.</para>
    /// <para>背包、加工站和生物编辑台共用的工具窗口。</para>
    /// </summary>
    public ToolWindowSystem? ToolWindow { get; internal set; }

    /// <summary>
    /// <para>The global audio manager.</para>
    /// <para>全局音频管理器。</para>
    /// </summary>
    public AudioManager Audio => ((GameAppContext)AppContext).Audio;


    private InventoryDragController? _dragController;
    private CraftingComponent? _crafting;
    private ContainerComponent? _containers;

    /// <summary>
    /// <para>The shared drag-and-drop controller for hotbar and backpack slots.</para>
    /// <para>快捷栏与背包槽位共用的拖拽控制器。</para>
    /// </summary>
    /// <remarks>
    /// <para>
    /// Created lazily because systems attach during the base constructor, before
    /// derived constructor bodies run.
    /// </para>
    /// <para>
    /// 延迟创建，因为系统在基类构造函数中就会 Attach，此时派生类构造函数体尚未执行。
    /// </para>
    /// </remarks>
    public InventoryDragController DragController =>
        _dragController ??= new InventoryDragController(this, (GameAppContext)AppContext);

    /// <summary>
    /// <para>The player's item inventory for this world.</para>
    /// <para>当前世界的玩家物品栏。</para>
    /// </summary>
    public PlayerInventory Inventory { get; } = new();

    /// <summary>
    /// <para>The shared crafting component used by every crafting UI.</para>
    /// <para>所有合成界面共用的合成组件。</para>
    /// </summary>
    public CraftingComponent Crafting => _crafting ??= new CraftingComponent(this);

    /// <summary>
    /// <para>Chest and station storage containers.</para>
    /// <para>箱子与加工站的存储容器。</para>
    /// </summary>
    public ContainerComponent Containers => _containers ??= new ContainerComponent(this);

    /// <summary>
    /// <para>The player entity created by the scene.</para>
    /// <para>场景创建的玩家实体。</para>
    /// </summary>
    public Entity? PlayerEntity { get; set; }

    /// <summary>
    /// <para>World position where a dead player respawns.</para>
    /// <para>玩家死亡后的重生位置。</para>
    /// </summary>
    public Vector2 PlayerSpawnPosition { get; set; }

    /// <summary>
    /// <para>The camera entity created by the scene.</para>
    /// <para>场景创建的相机实体。</para>
    /// </summary>
    public Entity? CameraEntity { get; set; }
}