using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Circuits;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics;
using GlimmerWorks.Game.Graphics.Rendering;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>TileLayerSystem</para>
/// <para>绘制相机可见范围内的瓦片图层。</para>
/// </summary>
[UsedImplicitly]
public class TileLayerSystem : GameSystem
{
    private readonly List<Entity> _layerEntities = [];
    private readonly List<TileLayerComponent> _layers = [];
    private readonly Dictionary<(TileResource Resource, int VariantIndex), Material?[]> _materialCache = [];

    public override int Order => 0;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(TileLayerComponent), typeof(CameraComponent), typeof(Transform2D)];

    /// <summary>
    /// <para>Whether this render pass owns the given tile layer.</para>
    /// <para>当前渲染阶段是否负责绘制指定瓦片图层。</para>
    /// </summary>
    protected virtual bool ShouldDrawLayer(TileLayerTypes layer)
    {
        // Overlay layers are drawn after the light composite by OverlayTileLayerSystem.
        // 覆盖层由 OverlayTileLayerSystem 在光照合成之后绘制。
        return layer is not (TileLayerTypes.Signal or TileLayerTypes.Circuit);
    }

    public override void OnDraw(Renderer2D renderer)
    {
        if (_layers.Count == 0)
        {
            return;
        }

        var viewSize = renderer.ViewSize;
        if (viewSize.X <= 0 || viewSize.Y <= 0)
        {
            return;
        }

        var zoom = renderer.CameraZoom > 0.0001F ? renderer.CameraZoom : 1.0F;
        var halfWidth = viewSize.X * 0.5F / zoom;
        var halfHeight = viewSize.Y * 0.5F / zoom;
        var cameraPosition = renderer.CameraPosition;

        var minTileX = Math.Max(World.WorldMinTileX,
            FloorToInt((cameraPosition.X - halfWidth) / EngineConstant.TilePixelSize));
        var maxTileX = Math.Min(World.WorldMaxTileX,
            FloorToInt((cameraPosition.X + halfWidth - 0.001F) / EngineConstant.TilePixelSize));
        var minTileY = Math.Max(0,
            FloorToInt((cameraPosition.Y - halfHeight) / EngineConstant.TilePixelSize));
        var maxTileY = Math.Min(World.WorldSettings.Height - 1,
            FloorToInt((cameraPosition.Y + halfHeight - 0.001F) / EngineConstant.TilePixelSize));
        if (minTileX > maxTileX || minTileY > maxTileY)
        {
            return;
        }

        foreach (var layer in _layers)
        {
            DrawLayer(renderer, layer.Layer, minTileX, minTileY, maxTileX, maxTileY);
        }
    }

    public override void OnActivateStatusChanged(bool activate)
    {
        if (activate)
        {
            RefreshLayers();
            return;
        }

        _layers.Clear();
        _materialCache.Clear();
    }

    /// <summary>
    /// <para>Cache layer components on the tick thread so drawing never touches ECS.</para>
    /// <para>在 Tick 线程缓存图层组件，绘制时不再访问 ECS。</para>
    /// </summary>
    private void RefreshLayers()
    {
        Entities.Query<TileLayerComponent>(_layerEntities);
        _layers.Clear();
        foreach (var layerEntity in _layerEntities)
        {
            var layer = Entities.GetComponent<TileLayerComponent>(layerEntity);
            if (ShouldDrawLayer(layer.Layer))
            {
                _layers.Add(layer);
            }
        }

        // The concrete render pass filters its own layers; sort the remaining ones by ZOrder.
        // 具体渲染阶段会过滤自己的图层；剩余图层按 ZOrder 排序。
        _layers.Sort(static (left, right) =>
        {
            var order = left.ZOrder.CompareTo(right.ZOrder);
            return order != 0 ? order : left.Layer.CompareTo(right.Layer);
        });
    }

    private void DrawLayer(Renderer2D renderer, TileLayerTypes layer, int minTileX, int minTileY,
        int maxTileX, int maxTileY)
    {
        // Signal/circuit devices are overlays, not part of the base world.
        // They are hidden unless the held item exposes the corresponding layer.
        // 信号/电路设备是覆盖层，不属于基础世界。只有手持物品开启对应图层时才绘制。
        if (layer == TileLayerTypes.Signal && !GameWorld.SignalLayerVisible)
        {
            return;
        }

        if (layer == TileLayerTypes.Circuit && !GameWorld.CircuitLayerVisible)
        {
            return;
        }

        var minChunk = new TileVector(minTileX, minTileY).ToChunkVertex();
        var maxChunk = new TileVector(maxTileX, maxTileY).ToChunkVertex();

        for (var chunkX = minChunk.X; chunkX <= maxChunk.X; chunkX += EngineConstant.ChunkEdgeTiles)
        {
            for (var chunkY = minChunk.Y; chunkY <= maxChunk.Y; chunkY += EngineConstant.ChunkEdgeTiles)
            {
                var chunk = World.GetChunk(new ChunkVertexVector(chunkX, chunkY));
                if (chunk == null)
                {
                    continue;
                }

                var localMinX = Math.Max(0, minTileX - chunkX);
                var localMaxX = Math.Min(EngineConstant.ChunkEdgeTiles - 1, maxTileX - chunkX);
                var localMinY = Math.Max(0, minTileY - chunkY);
                var localMaxY = Math.Min(EngineConstant.ChunkEdgeTiles - 1, maxTileY - chunkY);
                if (localMinX > localMaxX || localMinY > localMaxY)
                {
                    continue;
                }

                for (var localY = localMinY; localY <= localMaxY; localY++)
                {
                    for (var localX = localMinX; localX <= localMaxX; localX++)
                    {
                        var tileStatus = chunk.GetTileStatus(layer,
                            new ChunkRelativeVector((uint)localX, (uint)localY));
                        DrawTile(renderer, tileStatus, chunkX + localX, chunkY + localY, layer);
                    }
                }
            }
        }
    }

    private void DrawTile(Renderer2D renderer, TileStatus tileStatus, int tileX, int tileY,
        TileLayerTypes layer)
    {
        // A multi-cell tile is stored in every covered cell for collision/occupancy,
        // but only its origin draws the full material.
        // 多格瓦片会写入所有覆盖格以参与碰撞与占位，但只有原点绘制完整材质。
        if (tileStatus.IsLargeTilePart &&
            (tileStatus.LargeTileOrigin.X != tileX || tileStatus.LargeTileOrigin.Y != tileY))
        {
            return;
        }

        var tileResource = tileStatus.TileResource;
        if (tileResource == null ||
            (tileResource.MaterialLayerList.Count == 0 && tileResource.StateVariants.Count == 0))
        {
            return;
        }

        // Rule tiles choose a state variant from their neighbour connection mask.
        // 规则瓦片根据邻居连接掩码选择外观变体。
        var materialLayers = TileRuleResolver.Resolve(
            tileResource,
            World,
            new TileVector(tileX, tileY),
            layer,
            tileStatus.Rotation,
            out var variantIndex);
        if (materialLayers.Count == 0)
        {
            return;
        }

        var materials = GetOrLoadMaterials(renderer, tileResource, variantIndex, materialLayers);
        if (materials.Length == 0)
        {
            return;
        }

        var (rotatedWidth, rotatedHeight) = TileRotationExtensions.RotatedSize(
            Math.Max(1, tileResource.Width), Math.Max(1, tileResource.Height), tileStatus.Rotation);
        var worldRect = new WorldRect(
            tileX * (float)EngineConstant.TilePixelSize,
            tileY * (float)EngineConstant.TilePixelSize,
            rotatedWidth * (float)EngineConstant.TilePixelSize,
            rotatedHeight * (float)EngineConstant.TilePixelSize);

        var circuitTint = GetCircuitTint(tileResource, tileX, tileY, layer);

        // Draw every layer in material-list order: base tile first, overlay layers after it.
        // 按材质列表顺序绘制每个图层：基础瓦片在前，覆盖层在后。
        for (var i = 0; i < materials.Length; i++)
        {
            var material = materials[i];
            if (material == null)
            {
                continue;
            }

            var offset = RotateOffset(
                materialLayers[i].OffsetPixels.X,
                materialLayers[i].OffsetPixels.Y,
                tileStatus.Rotation);
            var layerRect = new WorldRect(
                worldRect.CenterX + offset.X - worldRect.Width * 0.5F,
                worldRect.CenterY + offset.Y - worldRect.Height * 0.5F,
                worldRect.Width,
                worldRect.Height);
            renderer.DrawMaterialWorld(material, layerRect, circuitTint, null, tileStatus.Rotation);
        }
    }

    private static (float X, float Y) RotateOffset(float x, float y, TileRotation rotation)
    {
        return rotation switch
        {
            TileRotation.Deg90 => (y, -x),
            TileRotation.Deg180 => (-x, -y),
            TileRotation.Deg270 => (-y, x),
            _ => (x, y)
        };
    }

    private Color? GetCircuitTint(TileResource tileResource, int tileX, int tileY,
        TileLayerTypes layer)
    {
        if (!tileResource.CircuitDevice.IsValid)
        {
            return null;
        }

        if (!GameWorld.CircuitVisual.Current.Tiles.TryGetValue(
                new CircuitVisualKey(new TileVector(tileX, tileY), layer), out var visual))
        {
            return null;
        }

        return visual.Kind switch
        {
            CircuitDeviceKind.Wire => visual.IsOn
                ? new Color(255, 255, 255, 255)
                : new Color(150, 110, 80, 255),
            CircuitDeviceKind.Switch => visual.IsOn
                ? new Color(120, 255, 150, 255)
                : new Color(190, 190, 190, 255),
            CircuitDeviceKind.Lamp => visual.IsOn
                ? new Color(255, 240, 140, 255)
                : new Color(110, 110, 120, 255),
            _ => visual.IsOn
                ? new Color(150, 230, 255, 255)
                : new Color(200, 200, 210, 255)
        };
    }

    private Material?[] GetOrLoadMaterials(Renderer2D renderer, TileResource tileResource,
        int variantIndex, IReadOnlyList<MaterialLayer> materialLayers)
    {
        var key = (tileResource, variantIndex);
        if (_materialCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var materials = new Material?[materialLayers.Count];
        for (var i = 0; i < materials.Length; i++)
        {
            materials[i] = renderer.LoadMaterial(materialLayers[i].Material);
        }

        _materialCache[key] = materials;
        return materials;
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}
