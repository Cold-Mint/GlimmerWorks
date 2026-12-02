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
    private readonly Dictionary<TileResource, Material?> _materialCache = [];

    public override int Order => 0;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(TileLayerComponent), typeof(CameraComponent), typeof(Transform2D)];

    public override void OnDraw(Renderer2D renderer)
    {
        Entities.Query<TileLayerComponent>(_layerEntities);
        if (_layerEntities.Count == 0)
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

        foreach (var layer in _layers)
        {
            DrawLayer(renderer, layer.Layer, minTileX, minTileY, maxTileX, maxTileY);
        }
    }

    public override void OnActivateStatusChanged(bool activate)
    {
        if (!activate)
        {
            _materialCache.Clear();
        }
    }

    private void DrawLayer(Renderer2D renderer, TileLayerType layer, int minTileX, int minTileY,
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
        var tileResource = tileStatus.TileResource;
        if (tileResource == null || tileResource.MaterialList.Count == 0)
        {
            return;
        }

        var material = GetOrLoadMaterial(renderer, tileResource);
        if (material == null)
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
        renderer.DrawMaterialWorld(material, worldRect);
    }

    private Material? GetOrLoadMaterial(Renderer2D renderer, TileResource tileResource)
    {
        if (_materialCache.TryGetValue(tileResource, out var cached))
        {
            return cached;
        }

        var material = renderer.LoadMaterial(tileResource.MaterialList[0]);
        _materialCache[tileResource] = material;
        return material;
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}
