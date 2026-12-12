using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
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
    private readonly Dictionary<TileResource, Material?[]> _materialCache = [];

    public override int Order => 0;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(TileLayerComponent), typeof(CameraComponent), typeof(Transform2D)];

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
            _layers.Add(Entities.GetComponent<TileLayerComponent>(layerEntity));
        }

        // Background -> decoration -> ground.
        // 背景 -> 背景装饰 -> 地面。
        _layers.Sort(static (left, right) =>
        {
            var order = left.ZOrder.CompareTo(right.ZOrder);
            return order != 0 ? order : left.Layer.CompareTo(right.Layer);
        });
    }

    private void DrawLayer(Renderer2D renderer, TileLayerTypes layer, int minTileX, int minTileY,
        int maxTileX, int maxTileY)
    {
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
                        DrawTile(renderer, tileStatus, chunkX + localX, chunkY + localY);
                    }
                }
            }
        }
    }

    private void DrawTile(Renderer2D renderer, TileStatus tileStatus, int tileX, int tileY)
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
        if (tileResource == null || tileResource.MaterialLayerList.Count == 0)
        {
            return;
        }

        var materials = GetOrLoadMaterials(renderer, tileResource);
        if (materials.Length == 0)
        {
            return;
        }

        var width = Math.Max(1, tileResource.Width) * (float)EngineConstant.TilePixelSize;
        var height = Math.Max(1, tileResource.Height) * (float)EngineConstant.TilePixelSize;
        var worldRect = new WorldRect(
            tileX * (float)EngineConstant.TilePixelSize,
            tileY * (float)EngineConstant.TilePixelSize,
            width,
            height);

        // Draw every layer in material-list order: base tile first, overlay layers after it.
        // 按材质列表顺序绘制每个图层：基础瓦片在前，覆盖层在后。
        for (var i = 0; i < materials.Length; i++)
        {
            var material = materials[i];
            if (material == null)
            {
                continue;
            }

            var offset = tileResource.MaterialLayerList[i].OffsetPixels;
            var layerRect = new WorldRect(
                worldRect.Left + offset.X,
                worldRect.Bottom + offset.Y,
                worldRect.Width,
                worldRect.Height);
            renderer.DrawMaterialWorld(material, layerRect);
        }
    }

    private Material?[] GetOrLoadMaterials(Renderer2D renderer, TileResource tileResource)
    {
        if (_materialCache.TryGetValue(tileResource, out var cached))
        {
            return cached;
        }

        var materials = new Material?[tileResource.MaterialLayerList.Count];
        for (var i = 0; i < materials.Length; i++)
        {
            materials[i] = renderer.LoadMaterial(tileResource.MaterialLayerList[i].Material);
        }

        _materialCache[tileResource] = materials;
        return materials;
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}
