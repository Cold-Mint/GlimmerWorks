using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.World.Circuits;

/// <summary>
/// <para>The side of a tile a circuit port is attached to.</para>
/// <para>电路端口所在的瓦片边。</para>
/// </summary>
public enum CircuitSide
{
    Bottom,
    Top,
    Left,
    Right
}

/// <summary>
/// <para>Whether a port consumes, drives or both consumes and drives a network.</para>
/// <para>端口是输入、输出还是双向。</para>
/// </summary>
public enum CircuitPortDirection
{
    Input,
    Output,
    Bidirectional
}

/// <summary>
/// <para>The built-in circuit device behaviours.</para>
/// <para>内置电路设备行为。</para>
/// </summary>
public enum CircuitDeviceKind
{
    Wire,
    And,
    Or,
    Not,
    Switch,
    Lamp
}

/// <summary>
/// <para>Stable identity of one circuit device in the world.</para>
/// <para>世界中一个电路设备的稳定标识。</para>
/// </summary>
public readonly record struct CircuitNodeKey(
    TileVector Tile,
    TileLayerTypes Layer,
    int DeviceSlot = 0);

/// <summary>
/// <para>Stable identity of one port group inside a node.</para>
/// <para>节点内部一个端口组的稳定标识。</para>
/// </summary>
public readonly record struct CircuitGroupKey(
    CircuitNodeKey Node,
    int GroupIndex);

/// <summary>
/// <para>Identity of one circuit visual entry. Nodes on different overlay layers may share a tile.</para>
/// <para>一个电路视觉条目的标识。不同覆盖层上的节点可以位于同一格。</para>
/// </summary>
public readonly record struct CircuitVisualKey(
    TileVector Tile,
    TileLayerTypes Layer);

/// <summary>
/// <para>A port definition from a circuit device resource.</para>
/// <para>电路设备资源中的端口定义。</para>
/// </summary>
public sealed class CircuitPortResource
{
    [TomlPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [TomlPropertyName("cell_x")]
    public int CellX { get; set; }

    [TomlPropertyName("cell_y")]
    public int CellY { get; set; }

    [TomlPropertyName("side")]
    public CircuitSide Side { get; set; }

    [TomlPropertyName("direction")]
    public CircuitPortDirection Direction { get; set; }

    [TomlPropertyName("contact")]
    public int Contact { get; set; }

    [TomlPropertyName("visual_anchor")]
    public Vector2DResource VisualAnchor { get; set; } = new();
}

/// <summary>
/// <para>A set of ports that are internally connected.</para>
/// <para>内部互相连通的端口集合。</para>
/// </summary>
public sealed class CircuitGroupResource
{
    [TomlPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [TomlPropertyName("domain")]
    public string Domain { get; set; } = "signal";

    [TomlPropertyName("ports")]
    public List<string> Ports { get; set; } = [];
}

/// <summary>
/// <para>A data-driven circuit device attached to a tile.</para>
/// <para>挂载在瓦片上的数据驱动电路设备。</para>
/// </summary>
[Attributes.DataPackResource("circuit_device")]
public sealed class CircuitDeviceResource : Resource
{
    [TomlPropertyName("kind")]
    public CircuitDeviceKind Kind { get; set; } = CircuitDeviceKind.Wire;

    [TomlPropertyName("ports")]
    public List<CircuitPortResource> Ports { get; set; } = [];

    [TomlPropertyName("groups")]
    public List<CircuitGroupResource> Groups { get; set; } = [];

    [TomlPropertyName("state_slots")]
    public int StateSlots { get; set; }

    [TomlPropertyName("parameters")]
    public Dictionary<string, double> Parameters { get; set; } = [];
}

/// <summary>
/// <para>One instantiated port with its canonical cell and side.</para>
/// <para>一个实例化端口及其规范格子和朝向。</para>
/// </summary>
public sealed class CircuitPort
{
    public int Index { get; init; }
    public int GroupIndex { get; init; }
    public int CellX { get; init; }
    public int CellY { get; init; }
    public CircuitSide Side { get; init; }
    public CircuitPortDirection Direction { get; init; }
    public int Contact { get; init; }

    public (int X, int Y) GetRotatedCell(TileRotation rotation, int width, int height)
    {
        return TileRotationExtensions.RotateCell(CellX, CellY, width, height, rotation);
    }

    public CircuitSide GetRotatedSide(TileRotation rotation)
    {
        var side = Side;
        for (var i = 0; i < (int)rotation - 1; i++)
        {
            side = side switch
            {
                CircuitSide.Left => CircuitSide.Top,
                CircuitSide.Top => CircuitSide.Right,
                CircuitSide.Right => CircuitSide.Bottom,
                CircuitSide.Bottom => CircuitSide.Left,
                _ => side
            };
        }

        return side;
    }
}

/// <summary>
/// <para>One circuit device instance in a loaded chunk.</para>
/// <para>已加载区块中的一个电路设备实例。</para>
/// </summary>
public sealed class CircuitNode
{
    public CircuitNodeKey Key { get; init; }
    public TileRotation Rotation { get; init; }
    public TileResource Tile { get; init; } = null!;
    public CircuitDeviceResource Device { get; init; } = null!;
    public CircuitPort[] Ports { get; init; } = [];
    public int[] GroupIds { get; init; } = [];
    public int[] InputGroupIndices { get; init; } = [];
    public int[] OutputGroupIndices { get; init; } = [];

    /// <summary>
    /// <para>Persistent device state: switch level, battery charge, timer, etc.</para>
    /// <para>持久化设备状态：开关电平、电量、计时器等。</para>
    /// </summary>
    public double[] State { get; set; } = [];

    /// <summary>
    /// <para>Last evaluated value used by lamps and debug overlays.</para>
    /// <para>灯和调试覆盖层使用的最近求解值。</para>
    /// </summary>
    public double LastValue { get; set; }
}

/// <summary>
/// <para>One electrically common group of ports.</para>
/// <para>一组电气互通的端口。</para>
/// </summary>
public sealed class CircuitPortGroup
{
    public int Id { get; init; }
    public CircuitGroupKey Key { get; init; }
    public int NodeId { get; init; }
    public string Domain { get; init; } = "signal";
    public List<int> PortIndices { get; init; } = [];
    public int NetworkId { get; set; } = -1;
    public double DriverValue { get; set; }
}

/// <summary>
/// <para>A connected component of port groups that share one domain.</para>
/// <para>同一域内互相连通的端口组。</para>
/// </summary>
public sealed class CircuitNetwork
{
    public int Id { get; init; }
    public string Domain { get; init; } = "signal";
    public List<int> GroupIds { get; init; } = [];
    public List<int> NodeIds { get; init; } = [];
    public double Value { get; set; }
    public bool Dirty { get; set; } = true;
}

/// <summary>
/// <para>An immutable tile state used by the render thread.</para>
/// <para>渲染线程使用的不可变瓦片状态。</para>
/// </summary>
public readonly record struct CircuitTileVisual(
    CircuitDeviceKind Kind,
    double Value,
    bool IsOn);

/// <summary>
/// <para>Immutable circuit state published once per simulation tick.</para>
/// <para>每个模拟 Tick 发布一次的不可变电路状态。</para>
/// </summary>
public sealed class CircuitFrameSnapshot
{
    public static readonly CircuitFrameSnapshot Empty = new(
        new Dictionary<CircuitVisualKey, CircuitTileVisual>(), 0);

    public CircuitFrameSnapshot(IReadOnlyDictionary<CircuitVisualKey, CircuitTileVisual> tiles,
        long version)
    {
        Tiles = tiles;
        Version = version;
    }

    public IReadOnlyDictionary<CircuitVisualKey, CircuitTileVisual> Tiles { get; }
    public long Version { get; }
}

/// <summary>
/// <para>One saved circuit device state.</para>
/// <para>一个保存的电路设备状态。</para>
/// </summary>
public readonly record struct CircuitStateSnapshot(
    CircuitNodeKey Key,
    ResourceRef Device,
    double[] State);
