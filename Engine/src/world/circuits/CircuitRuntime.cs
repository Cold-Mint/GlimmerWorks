using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Generator;

namespace GlimmerWorks.Engine.World.Circuits;

/// <summary>
/// <para>
/// Dimension-scoped circuit graph. Nodes and groups exist only for loaded chunks;
/// device state survives chunk unloading. Networks are rebuilt from the tile layout.
/// </para>
/// <para>
/// 维度级电路图。节点和端口组只存在于已加载区块；设备状态在区块卸载后保留。
/// 网络根据瓦片布局重新构建。
/// </para>
/// </summary>
public sealed class CircuitRuntime
{
    private const int MaxSignalIterations = 64;

    private readonly Dictionary<CircuitNodeKey, int> _nodeIds = [];
    private readonly List<CircuitNode?> _nodes = [];
    private readonly Dictionary<CircuitGroupKey, int> _groupIds = [];
    private readonly List<CircuitPortGroup?> _groups = [];
    private readonly List<CircuitNetwork> _networks = [];
    private readonly Dictionary<ChunkVertexVector, List<int>> _chunkNodes = [];
    private readonly Dictionary<CircuitNodeKey, SleepingState> _sleepingState = [];
    private readonly HashSet<ChunkVertexVector> _pendingLoads = [];
    private readonly HashSet<(TileVector Tile, TileLayerTypes Layer)> _pendingTileChanges = [];

    private WorldContext? _world;
    private bool _topologyDirty = true;
    private bool _signalDirty = true;
    private long _snapshotVersion;
    private CircuitFrameSnapshot _publishedSnapshot = CircuitFrameSnapshot.Empty;

    private readonly record struct SleepingState(ResourceRef Device, double[] State);

    /// <summary>
    /// <para>Attach the runtime to a world.</para>
    /// <para>把运行时附加到世界。</para>
    /// </summary>
    public void Attach(WorldContext world)
    {
        _world = world;
        _topologyDirty = true;
        _signalDirty = true;
    }

    /// <summary>
    /// <para>Detach and release all runtime-only data.</para>
    /// <para>解绑并释放所有仅运行时数据。</para>
    /// </summary>
    public void Detach()
    {
        _world = null;
        _nodeIds.Clear();
        _nodes.Clear();
        _groupIds.Clear();
        _groups.Clear();
        _networks.Clear();
        _chunkNodes.Clear();
        _pendingLoads.Clear();
        _pendingTileChanges.Clear();
        _sleepingState.Clear();
        _publishedSnapshot = CircuitFrameSnapshot.Empty;
        _topologyDirty = true;
        _signalDirty = true;
    }

    /// <summary>
    /// <para>Queue a newly generated chunk for circuit scanning.</para>
    /// <para>把新生成的区块加入电路扫描队列。</para>
    /// </summary>
    public void OnChunkLoaded(ChunkVertexVector chunk)
    {
        _pendingLoads.Add(chunk);
    }

    /// <summary>
    /// <para>Remove all nodes owned by a chunk and preserve their persistent state.</para>
    /// <para>移除区块拥有的全部节点，并保留其持久状态。</para>
    /// </summary>
    public void OnChunkUnloading(ChunkVertexVector chunk)
    {
        if (!_chunkNodes.Remove(chunk, out var nodeIds))
        {
            return;
        }

        foreach (var nodeId in nodeIds)
        {
            RemoveNode(nodeId, saveState: true);
        }

        _topologyDirty = true;
        _signalDirty = true;
    }

    /// <summary>
    /// <para>Queue a tile change for processing on the circuit tick.</para>
    /// <para>把瓦片变更加入电路 Tick 的处理队列。</para>
    /// </summary>
    public void NotifyTileChanged(TileVector tile, TileLayerTypes layer)
    {
        _pendingTileChanges.Add((tile, layer));
        _signalDirty = true;
    }

    /// <summary>
    /// <para>Run one circuit tick: structural updates, network rebuild and signal solve.</para>
    /// <para>运行一次电路 Tick：结构更新、网络重建与信号求解。</para>
    /// </summary>
    public void Tick(long globalTick, long deltaMs)
    {
        if (_world == null)
        {
            return;
        }

        ProcessPendingLoads();
        ProcessPendingTileChanges();

        if (_topologyDirty)
        {
            RebuildNetworks();
            _topologyDirty = false;
            _signalDirty = true;
        }

        if (_signalDirty)
        {
            SolveSignalNetworks();
            _signalDirty = false;
            _snapshotVersion++;
        }
    }

    /// <summary>
    /// <para>Try to get the circuit node at a tile cell. Large tile parts resolve to their origin.</para>
    /// <para>尝试获取格子上的电路节点。多格瓦片的部分会解析到原点。</para>
    /// </summary>
    public bool TryGetNode(TileVector tile, TileLayerTypes layer, out CircuitNode node)
    {
        node = null!;
        if (_world == null)
        {
            return false;
        }

        var status = _world.GetTileStatus(tile, layer);
        if (status?.TileResource?.CircuitDevice.IsValid != true)
        {
            return false;
        }

        var origin = status.IsLargeTilePart ? status.LargeTileOrigin : tile;
        if (!_nodeIds.TryGetValue(new CircuitNodeKey(origin, layer), out var nodeId))
        {
            return false;
        }

        node = _nodes[nodeId]!;
        return true;
    }

    /// <summary>
    /// <para>Try to get the current logical signal level at a tile.</para>
    /// <para>尝试获取某个瓦片当前逻辑信号电平。</para>
    /// </summary>
    public bool TryGetSignalState(TileVector tile, TileLayerTypes layer, out bool isOn)
    {
        // The render thread asks for this while choosing a rule-tile appearance.
        // Read the immutable published snapshot instead of the mutable graph.
        // 渲染线程在选择规则瓦片外观时会调用这里。读取不可变发布快照，而不是可变图数据。
        var snapshot = Volatile.Read(ref _publishedSnapshot);
        if (snapshot.Tiles.TryGetValue(new CircuitVisualKey(tile, layer), out var visual))
        {
            isOn = visual.IsOn;
            return true;
        }

        isOn = false;
        return false;
    }

    /// <summary>
    /// <para>Toggle the first switch found under a tile.</para>
    /// <para>切换格子下找到的第一个开关。</para>
    /// </summary>
    public bool TryToggleSwitch(TileVector tile)
    {
        return TryToggleSwitch(tile, includeSignalLayer: true, includeCircuitLayer: true);
    }

    /// <summary>
    /// <para>Toggle the first switch found under a tile, respecting overlay visibility.</para>
    /// <para>切换格子下找到的第一个开关，并遵守覆盖层可见性。</para>
    /// </summary>
    public bool TryToggleSwitch(TileVector tile, bool includeSignalLayer, bool includeCircuitLayer)
    {
        foreach (var layer in CircuitLayerOrder)
        {
            if (layer == TileLayerTypes.Signal && !includeSignalLayer)
            {
                continue;
            }

            if (layer == TileLayerTypes.Circuit && !includeCircuitLayer)
            {
                continue;
            }

            if (TryToggleSwitch(tile, layer))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// <para>Toggle a switch on one layer.</para>
    /// <para>切换指定图层的开关。</para>
    /// </summary>
    public bool TryToggleSwitch(TileVector tile, TileLayerTypes layer)
    {
        if (!TryGetNode(tile, layer, out var node) || node.Device.Kind != CircuitDeviceKind.Switch)
        {
            return false;
        }

        if (node.State.Length == 0)
        {
            node.State = new double[1];
        }

        node.State[0] = node.State[0] > 0.5 ? 0.0 : 1.0;
        node.LastValue = node.State[0];
        _signalDirty = true;
        return true;
    }

    /// <summary>
    /// <para>Capture every persistent device state, including devices in unloaded chunks.</para>
    /// <para>捕获全部持久设备状态，包括未加载区块中的设备。</para>
    /// </summary>
    public IReadOnlyList<CircuitStateSnapshot> CaptureStateSnapshot()
    {
        var result = new List<CircuitStateSnapshot>(_nodes.Count + _sleepingState.Count);
        foreach (var node in _nodes)
        {
            if (node == null || node.Device.StateSlots <= 0)
            {
                continue;
            }

            result.Add(new CircuitStateSnapshot(node.Key, GetDeviceReference(node.Device),
                (double[])node.State.Clone()));
        }

        foreach (var (key, sleeping) in _sleepingState)
        {
            result.Add(new CircuitStateSnapshot(key, sleeping.Device.Clone(),
                (double[])sleeping.State.Clone()));
        }

        return result;
    }

    /// <summary>
    /// <para>Restore saved device states. Loaded nodes receive the state immediately.</para>
    /// <para>恢复保存的设备状态。已加载节点会立即接收状态。</para>
    /// </summary>
    public void RestoreStateSnapshot(IEnumerable<CircuitStateSnapshot> states)
    {
        foreach (var state in states)
        {
            var copy = state.State is null ? [] : (double[])state.State.Clone();
            var device = state.Device ?? new ResourceRef();
            if (_nodeIds.TryGetValue(state.Key, out var nodeId) && _nodes[nodeId] is { } node)
            {
                if (ReferenceEqualsDevice(node.Device, device))
                {
                    node.State = copy;
                    continue;
                }
            }

            _sleepingState[state.Key] = new SleepingState(device.Clone(), copy);
        }

        _signalDirty = true;
    }

    /// <summary>
    /// <para>Build an immutable visual snapshot for the render thread.</para>
    /// <para>为渲染线程构建不可变视觉快照。</para>
    /// </summary>
    public CircuitFrameSnapshot CaptureVisualSnapshot()
    {
        var tiles = new Dictionary<CircuitVisualKey, CircuitTileVisual>();
        foreach (var node in _nodes)
        {
            if (node == null)
            {
                continue;
            }

            tiles[new CircuitVisualKey(node.Key.Tile, node.Key.Layer)] = new CircuitTileVisual(
                node.Device.Kind,
                node.LastValue,
                node.LastValue > 0.5);
        }

        var snapshot = new CircuitFrameSnapshot(tiles, _snapshotVersion);
        Volatile.Write(ref _publishedSnapshot, snapshot);
        return snapshot;
    }

    private static readonly TileLayerTypes[] CircuitLayerOrder =
    [
        TileLayerTypes.Signal,
        TileLayerTypes.Circuit,
        TileLayerTypes.Ground,
        TileLayerTypes.BackgroundDecoration,
        TileLayerTypes.BackGroud
    ];

    private static readonly TileLayerTypes[] AllTileLayers = Enum.GetValues<TileLayerTypes>();

    private void ProcessPendingLoads()
    {
        if (_pendingLoads.Count == 0 || _world == null)
        {
            return;
        }

        var processed = new List<ChunkVertexVector>(_pendingLoads.Count);
        foreach (var chunkVertex in _pendingLoads)
        {
            var chunk = _world.GetChunk(chunkVertex);
            if (chunk == null)
            {
                processed.Add(chunkVertex);
                continue;
            }

            for (var index = 0; index < EngineConstant.ChunkTileCount; index++)
            {
                var local = CoordinateConverter.FromChunkTileIndex(index);
                var tile = chunkVertex.ToTile(local);
                foreach (var layer in AllTileLayers)
                {
                    var status = chunk.GetTileStatus(layer, index);
                    if (status?.TileResource?.CircuitDevice.IsValid != true)
                    {
                        continue;
                    }

                    if (status.IsLargeTilePart && status.LargeTileOrigin != tile)
                    {
                        continue;
                    }

                    TryCreateNode(new CircuitNodeKey(tile, layer), status);
                }
            }

            processed.Add(chunkVertex);
        }

        foreach (var chunk in processed)
        {
            _pendingLoads.Remove(chunk);
        }

        _topologyDirty = true;
    }

    private void ProcessPendingTileChanges()
    {
        if (_pendingTileChanges.Count == 0 || _world == null)
        {
            return;
        }

        foreach (var (tile, layer) in _pendingTileChanges)
        {
            var status = _world.GetTileStatus(tile, layer);
            var oldNodeKey = new CircuitNodeKey(tile, layer);
            if (_nodeIds.TryGetValue(oldNodeKey, out var oldNodeId))
            {
                var oldNode = _nodes[oldNodeId];
                var preserve = oldNode != null &&
                               status?.TileResource?.CircuitDevice.IsValid == true &&
                               ReferenceEqualsDevice(oldNode.Device, status.TileResource.CircuitDevice);
                var state = preserve ? (double[])oldNode!.State.Clone() : null;
                RemoveNode(oldNodeId, saveState: false);

                if (status != null && status.TileResource?.CircuitDevice.IsValid == true)
                {
                    var origin = status.IsLargeTilePart ? status.LargeTileOrigin : tile;
                    if (origin == tile)
                    {
                        TryCreateNode(new CircuitNodeKey(origin, layer), status, state);
                    }
                }

                continue;
            }

            if (status != null && status.TileResource?.CircuitDevice.IsValid == true)
            {
                var origin = status.IsLargeTilePart ? status.LargeTileOrigin : tile;
                if (origin != tile)
                {
                    continue;
                }

                TryCreateNode(new CircuitNodeKey(origin, layer), status);
            }
        }

        _pendingTileChanges.Clear();
        _topologyDirty = true;
    }

    private bool TryCreateNode(CircuitNodeKey key, TileStatus status, double[]? restoredState = null)
    {
        if (_world == null || _nodeIds.ContainsKey(key))
        {
            return false;
        }

        var tile = status.TileResource;
        if (tile == null || !tile.CircuitDevice.IsValid)
        {
            return false;
        }

        var device = _world.AppContext.DataRepository.Get<CircuitDeviceResource>(tile.CircuitDevice);
        if (device == null)
        {
            LogCat.Warn(
                $"[Circuit] missing device '{tile.CircuitDevice.ResourceId}' for tile " +
                $"'{tile.PackId}:{tile.ResourceId}' at {key.Tile}");
            return false;
        }

        var portIndexById = new Dictionary<string, int>(StringComparer.Ordinal);
        var devicePorts = device.Ports ?? [];
        var deviceGroups = device.Groups ?? [];
        var ports = new List<CircuitPort>(devicePorts.Count);
        for (var index = 0; index < devicePorts.Count; index++)
        {
            var definition = devicePorts[index];
            if (!string.IsNullOrWhiteSpace(definition.Id))
            {
                portIndexById[definition.Id] = index;
            }

            ports.Add(new CircuitPort
            {
                Index = index,
                GroupIndex = -1,
                CellX = definition.CellX,
                CellY = definition.CellY,
                Side = definition.Side,
                Direction = definition.Direction,
                Contact = definition.Contact
            });
        }

        var nodeId = _nodes.Count;
        var groupIds = new int[deviceGroups.Count];
        var inputGroups = new List<int>();
        var outputGroups = new List<int>();

        for (var groupIndex = 0; groupIndex < deviceGroups.Count; groupIndex++)
        {
            var definition = deviceGroups[groupIndex];
            var groupKey = new CircuitGroupKey(key, groupIndex);
            var groupId = _groups.Count;
            var group = new CircuitPortGroup
            {
                Id = groupId,
                Key = groupKey,
                NodeId = nodeId,
                Domain = string.IsNullOrWhiteSpace(definition.Domain) ? "signal" : definition.Domain,
                PortIndices = []
            };

            foreach (var portId in definition.Ports ?? [])
            {
                if (!portIndexById.TryGetValue(portId, out var portIndex))
                {
                    LogCat.Warn(
                        $"[Circuit] device '{device.PackId}:{device.ResourceId}' group " +
                        $"'{definition.Id}' references missing port '{portId}'.");
                    continue;
                }

                var port = ports[portIndex];
                ports[portIndex] = new CircuitPort
                {
                    Index = port.Index,
                    GroupIndex = groupIndex,
                    CellX = port.CellX,
                    CellY = port.CellY,
                    Side = port.Side,
                    Direction = port.Direction,
                    Contact = port.Contact
                };
                group.PortIndices.Add(portIndex);
            }

            var hasInput = group.PortIndices.Any(index => ports[index].Direction == CircuitPortDirection.Input);
            var hasOutput = group.PortIndices.Any(index => ports[index].Direction == CircuitPortDirection.Output);
            if (hasInput)
            {
                inputGroups.Add(groupIndex);
            }

            if (hasOutput)
            {
                outputGroups.Add(groupIndex);
            }

            _groups.Add(group);
            _groupIds[groupKey] = groupId;
            groupIds[groupIndex] = groupId;
        }

        // Pure bidirectional groups are passive for wires, inputs for lamps and
        // controllable outputs for switches.
        // 纯双向组对导线是被动组，对灯是输入组，对开关是可控输出组。
        for (var groupIndex = 0; groupIndex < groupIds.Length; groupIndex++)
        {
            var group = _groups[groupIds[groupIndex]]!;
            var allBidirectional = group.PortIndices.Count > 0 &&
                                   group.PortIndices.All(index =>
                                       ports[index].Direction == CircuitPortDirection.Bidirectional);
            if (!allBidirectional)
            {
                continue;
            }

            switch (device.Kind)
            {
                case CircuitDeviceKind.Switch:
                    if (!outputGroups.Contains(groupIndex))
                    {
                        outputGroups.Add(groupIndex);
                    }

                    break;
                case CircuitDeviceKind.Lamp:
                    if (!inputGroups.Contains(groupIndex))
                    {
                        inputGroups.Add(groupIndex);
                    }

                    break;
            }
        }

        var stateLength = System.Math.Max(device.StateSlots,
            device.Kind == CircuitDeviceKind.Switch ? 1 : 0);
        var state = new double[stateLength];
        if (restoredState != null)
        {
            System.Array.Copy(restoredState, state,
                System.Math.Min(restoredState.Length, state.Length));
        }
        else if (_sleepingState.Remove(key, out var sleeping))
        {
            if (ReferenceEqualsDevice(device, sleeping.Device))
            {
                System.Array.Copy(sleeping.State, state,
                    System.Math.Min(sleeping.State.Length, state.Length));
            }
        }

        var node = new CircuitNode
        {
            Key = key,
            Rotation = status.Rotation,
            Tile = tile,
            Device = device,
            Ports = ports.ToArray(),
            GroupIds = groupIds,
            InputGroupIndices = inputGroups.Distinct().ToArray(),
            OutputGroupIndices = outputGroups.Distinct().ToArray(),
            State = state
        };

        _nodes.Add(node);
        _nodeIds[key] = nodeId;
        var chunk = key.Tile.ToChunkVertex();
        if (!_chunkNodes.TryGetValue(chunk, out var chunkNodeIds))
        {
            chunkNodeIds = [];
            _chunkNodes[chunk] = chunkNodeIds;
        }

        chunkNodeIds.Add(nodeId);
        _topologyDirty = true;
        _signalDirty = true;
        return true;
    }

    private void RemoveNode(int nodeId, bool saveState)
    {
        if (nodeId < 0 || nodeId >= _nodes.Count || _nodes[nodeId] is not { } node)
        {
            return;
        }

        if (saveState && node.Device.StateSlots > 0)
        {
            _sleepingState[node.Key] = new SleepingState(
                GetDeviceReference(node.Device),
                (double[])node.State.Clone());
        }

        foreach (var groupId in node.GroupIds)
        {
            if (groupId >= 0 && groupId < _groups.Count && _groups[groupId] is { } group)
            {
                _groupIds.Remove(group.Key);
                _groups[groupId] = null;
            }
        }

        _nodeIds.Remove(node.Key);
        _nodes[nodeId] = null;

        var chunk = node.Key.Tile.ToChunkVertex();
        if (_chunkNodes.TryGetValue(chunk, out var chunkNodeIds))
        {
            chunkNodeIds.Remove(nodeId);
            if (chunkNodeIds.Count == 0)
            {
                _chunkNodes.Remove(chunk);
            }
        }

        _topologyDirty = true;
        _signalDirty = true;
    }

    private void RebuildNetworks()
    {
        _networks.Clear();

        for (var index = 0; index < _groups.Count; index++)
        {
            if (_groups[index] is { } group)
            {
                group.NetworkId = -1;
                group.DriverValue = 0.0;
            }
        }

        var adjacency = BuildGroupAdjacency();
        var networkId = 0;
        for (var start = 0; start < _groups.Count; start++)
        {
            if (_groups[start] is not { } startGroup || startGroup.NetworkId >= 0)
            {
                continue;
            }

            var network = new CircuitNetwork
            {
                Id = networkId++,
                Domain = startGroup.Domain
            };
            var nodeIds = new HashSet<int>();
            var queue = new Queue<int>();
            queue.Enqueue(start);
            startGroup.NetworkId = network.Id;

            while (queue.Count > 0)
            {
                var groupId = queue.Dequeue();
                var group = _groups[groupId];
                if (group == null)
                {
                    continue;
                }

                network.GroupIds.Add(groupId);
                nodeIds.Add(group.NodeId);
                if (adjacency.TryGetValue(groupId, out var neighbors))
                {
                    foreach (var neighborId in neighbors)
                    {
                        if (_groups[neighborId] is not { } neighbor ||
                            neighbor.NetworkId >= 0 ||
                            !string.Equals(neighbor.Domain, network.Domain, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        neighbor.NetworkId = network.Id;
                        queue.Enqueue(neighborId);
                    }
                }
            }

            network.NodeIds.AddRange(nodeIds);
            _networks.Add(network);
        }
    }

    private Dictionary<int, List<int>> BuildGroupAdjacency()
    {
        var adjacency = new Dictionary<int, List<int>>();
        foreach (var node in _nodes)
        {
            if (node == null)
            {
                continue;
            }

            foreach (var port in node.Ports)
            {
                if (port.GroupIndex < 0 || port.GroupIndex >= node.GroupIds.Length)
                {
                    continue;
                }

                var groupId = node.GroupIds[port.GroupIndex];
                if (!TryFindNeighborGroup(node, port, out var neighborGroupId))
                {
                    continue;
                }

                AddAdjacency(adjacency, groupId, neighborGroupId);
                AddAdjacency(adjacency, neighborGroupId, groupId);
            }
        }

        return adjacency;
    }

    private static void AddAdjacency(Dictionary<int, List<int>> adjacency, int from, int to)
    {
        if (!adjacency.TryGetValue(from, out var list))
        {
            list = [];
            adjacency[from] = list;
        }

        if (!list.Contains(to))
        {
            list.Add(to);
        }
    }

    private bool TryFindNeighborGroup(CircuitNode node, CircuitPort port, out int neighborGroupId)
    {
        neighborGroupId = -1;
        if (_world == null)
        {
            return false;
        }

        var (cellX, cellY) = port.GetRotatedCell(node.Rotation, node.Tile.Width, node.Tile.Height);
        var side = port.GetRotatedSide(node.Rotation);
        var worldCell = new TileVector(node.Key.Tile.X + cellX, node.Key.Tile.Y + cellY);
        var (dx, dy) = side switch
        {
            CircuitSide.Left => (-1, 0),
            CircuitSide.Right => (1, 0),
            CircuitSide.Bottom => (0, -1),
            _ => (0, 1)
        };
        var neighborCell = new TileVector(worldCell.X + dx, worldCell.Y + dy);

        var neighborStatus = _world.GetTileStatus(neighborCell, node.Key.Layer);
        if (neighborStatus?.TileResource?.CircuitDevice.IsValid != true)
        {
            return false;
        }

        var origin = neighborStatus.IsLargeTilePart ? neighborStatus.LargeTileOrigin : neighborCell;
        if (!_nodeIds.TryGetValue(new CircuitNodeKey(origin, node.Key.Layer), out var neighborNodeId))
        {
            return false;
        }

        if (neighborNodeId == _nodeIds[node.Key])
        {
            return false;
        }

        var neighborNode = _nodes[neighborNodeId];
        if (neighborNode == null)
        {
            return false;
        }

        var oppositeSide = side switch
        {
            CircuitSide.Left => CircuitSide.Right,
            CircuitSide.Right => CircuitSide.Left,
            CircuitSide.Bottom => CircuitSide.Top,
            _ => CircuitSide.Bottom
        };
        var nodeGroupId = node.GroupIds[port.GroupIndex];
        if (nodeGroupId < 0 || nodeGroupId >= _groups.Count ||
            _groups[nodeGroupId] is not { } nodeGroup)
        {
            return false;
        }

        foreach (var neighborPort in neighborNode.Ports)
        {
            if (neighborPort.GroupIndex < 0 || neighborPort.GroupIndex >= neighborNode.GroupIds.Length)
            {
                continue;
            }

            var (neighborX, neighborY) = neighborPort.GetRotatedCell(
                neighborNode.Rotation, neighborNode.Tile.Width, neighborNode.Tile.Height);
            var neighborWorld = new TileVector(
                neighborNode.Key.Tile.X + neighborX,
                neighborNode.Key.Tile.Y + neighborY);
            if (neighborWorld != neighborCell)
            {
                continue;
            }

            if (neighborPort.GetRotatedSide(neighborNode.Rotation) != oppositeSide)
            {
                continue;
            }

            if (neighborPort.Contact != port.Contact)
            {
                continue;
            }

            if (!DirectionsCompatible(port.Direction, neighborPort.Direction))
            {
                continue;
            }

            var neighborGroupIdCandidate = neighborNode.GroupIds[neighborPort.GroupIndex];
            if (_groups[neighborGroupIdCandidate] is not { } neighborGroup ||
                !string.Equals(neighborGroup.Domain, nodeGroup.Domain, StringComparison.Ordinal))
            {
                continue;
            }

            neighborGroupId = neighborGroupIdCandidate;
            return true;
        }

        return false;
    }

    private static bool DirectionsCompatible(CircuitPortDirection left, CircuitPortDirection right)
    {
        if (left == CircuitPortDirection.Output && right == CircuitPortDirection.Input)
        {
            return true;
        }

        if (left == CircuitPortDirection.Input && right == CircuitPortDirection.Output)
        {
            return true;
        }

        return left == CircuitPortDirection.Bidirectional ||
               right == CircuitPortDirection.Bidirectional;
    }

    private void SolveSignalNetworks()
    {
        if (_world == null)
        {
            return;
        }

        var signalNetworks = _networks
            .Where(network => string.Equals(network.Domain, "signal", StringComparison.Ordinal))
            .ToArray();

        foreach (var network in signalNetworks)
        {
            network.Value = 0.0;
            foreach (var groupId in network.GroupIds)
            {
                if (_groups[groupId] is { } group)
                {
                    group.DriverValue = 0.0;
                }
            }
        }

        var orderedNodes = _nodes
            .Where(node => node != null)
            .Select(node => node!)
            .OrderBy(node => node.Key.Tile.Y)
            .ThenBy(node => node.Key.Tile.X)
            .ThenBy(node => (int)node.Key.Layer)
            .ToArray();

        for (var iteration = 0; iteration < MaxSignalIterations; iteration++)
        {
            foreach (var node in orderedNodes)
            {
                EvaluateSignalNode(node);
            }

            var changed = false;
            foreach (var network in signalNetworks)
            {
                var value = 0.0;
                foreach (var groupId in network.GroupIds)
                {
                    if (_groups[groupId] is { } group)
                    {
                        value = System.Math.Max(value, group.DriverValue);
                    }
                }

                if (System.Math.Abs(network.Value - value) > 0.0001)
                {
                    network.Value = value;
                    changed = true;
                }
            }

            if (!changed)
            {
                break;
            }
        }

        foreach (var node in orderedNodes)
        {
            node.LastValue = GetNodeValue(node);
        }
    }

    private void EvaluateSignalNode(CircuitNode node)
    {
        switch (node.Device.Kind)
        {
            case CircuitDeviceKind.Wire:
                return;

            case CircuitDeviceKind.Switch:
            {
                var value = node.State.Length > 0 && node.State[0] > 0.5 ? 1.0 : 0.0;
                SetOutputGroups(node, value);
                node.LastValue = value;
                return;
            }

            case CircuitDeviceKind.Lamp:
            {
                var value = GetInputValue(node);
                node.LastValue = value;
                if (node.State.Length > 0)
                {
                    node.State[0] = value;
                }

                return;
            }

            case CircuitDeviceKind.And:
            case CircuitDeviceKind.Or:
            case CircuitDeviceKind.Not:
            {
                var value = EvaluateGate(node);
                SetOutputGroups(node, value);
                node.LastValue = value;
                if (node.State.Length > 0)
                {
                    node.State[0] = value;
                }

                return;
            }
        }
    }

    private double EvaluateGate(CircuitNode node)
    {
        switch (node.Device.Kind)
        {
            case CircuitDeviceKind.Not:
                return GetInputValue(node) > 0.5 ? 0.0 : 1.0;

            case CircuitDeviceKind.And:
            {
                if (node.InputGroupIndices.Length == 0)
                {
                    return 0.0;
                }

                foreach (var groupIndex in node.InputGroupIndices)
                {
                    if (GetGroupValue(node, groupIndex) <= 0.5)
                    {
                        return 0.0;
                    }
                }

                return 1.0;
            }

            case CircuitDeviceKind.Or:
            {
                foreach (var groupIndex in node.InputGroupIndices)
                {
                    if (GetGroupValue(node, groupIndex) > 0.5)
                    {
                        return 1.0;
                    }
                }

                return 0.0;
            }

            default:
                return 0.0;
        }
    }

    private double GetInputValue(CircuitNode node)
    {
        var value = 0.0;
        foreach (var groupIndex in node.InputGroupIndices)
        {
            value = System.Math.Max(value, GetGroupValue(node, groupIndex));
        }

        return value;
    }

    private double GetGroupValue(CircuitNode node, int groupIndex)
    {
        if (groupIndex < 0 || groupIndex >= node.GroupIds.Length)
        {
            return 0.0;
        }

        var groupId = node.GroupIds[groupIndex];
        if (groupId < 0 || groupId >= _groups.Count || _groups[groupId] is not { } group)
        {
            return 0.0;
        }

        if (group.NetworkId < 0 || group.NetworkId >= _networks.Count)
        {
            return 0.0;
        }

        return _networks[group.NetworkId].Value;
    }

    private void SetOutputGroups(CircuitNode node, double value)
    {
        foreach (var groupIndex in node.OutputGroupIndices)
        {
            if (groupIndex < 0 || groupIndex >= node.GroupIds.Length)
            {
                continue;
            }

            var groupId = node.GroupIds[groupIndex];
            if (groupId >= 0 && groupId < _groups.Count && _groups[groupId] is { } group)
            {
                group.DriverValue = value;
            }
        }
    }

    private double GetNodeValue(CircuitNode node)
    {
        return node.Device.Kind switch
        {
            CircuitDeviceKind.Wire => GetMaxGroupValue(node),
            CircuitDeviceKind.Switch => node.State.Length > 0 && node.State[0] > 0.5 ? 1.0 : 0.0,
            CircuitDeviceKind.Lamp => GetInputValue(node),
            _ => GetMaxOutputValue(node)
        };
    }

    private double GetMaxGroupValue(CircuitNode node)
    {
        var value = 0.0;
        foreach (var groupIndex in Enumerable.Range(0, node.GroupIds.Length))
        {
            value = System.Math.Max(value, GetGroupValue(node, groupIndex));
        }

        return value;
    }

    private double GetMaxOutputValue(CircuitNode node)
    {
        var value = node.LastValue;
        foreach (var groupIndex in node.OutputGroupIndices)
        {
            value = System.Math.Max(value, GetGroupValue(node, groupIndex));
        }

        return value;
    }

    private static ResourceRef GetDeviceReference(CircuitDeviceResource device)
    {
        return new ResourceRef
        {
            RequesterPackId = device.PackId,
            TargetPackId = device.PackId,
            ResourceType = "circuit_device",
            ResourceId = device.ResourceId
        };
    }

    private static bool ReferenceEqualsDevice(CircuitDeviceResource device, ResourceRef reference)
    {
        return string.Equals(device.ResourceId, reference.ResourceId, StringComparison.Ordinal) &&
               (string.IsNullOrEmpty(reference.TargetPackId) ||
                string.Equals(device.PackId, reference.TargetPackId, StringComparison.Ordinal));
    }

    private static bool ReferenceEqualsDevice(ResourceRef left, ResourceRef right)
    {
        return string.Equals(left.ResourceId, right.ResourceId, StringComparison.Ordinal) &&
               (string.IsNullOrEmpty(left.TargetPackId) ||
                string.IsNullOrEmpty(right.TargetPackId) ||
                string.Equals(left.TargetPackId, right.TargetPackId, StringComparison.Ordinal));
    }
}
