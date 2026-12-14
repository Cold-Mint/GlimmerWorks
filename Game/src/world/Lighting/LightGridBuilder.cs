using System.Diagnostics;
using System.Runtime.CompilerServices;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Generator;

namespace GlimmerWorks.Game.World.Lighting;

/// <summary>
/// <para>A light that is not owned by a tile, such as a held item or a creature.</para>
/// <para>不由瓦片拥有的光源，例如手持物品或生物。</para>
/// </summary>
public readonly record struct LightSource(int TileX, int TileY, ResolvedLightEmission Light,
    float Phase);

/// <summary>
/// <para>
/// Builds a tile-resolution light map for the visible world window. It performs a
/// four-neighbour light propagation with independent RGB levels, sky light and tile
/// opacity, so overlapping colored lights blend per channel.
/// </para>
/// <para>
/// 为可见世界窗口构建瓦片分辨率的光照图。它执行四邻域 RGB 独立传播，包含天空光与
/// 瓦片挡光，因此不同颜色的光源可以按通道混合。
/// </para>
/// </summary>
public sealed class LightGridBuilder(TileLightResolver tileResolver)
{
    private const int MaxLevel = LightEmissionDefinition.MaxLevel;

    private static readonly SkyLightKeyframeResource[] DefaultSky =
    [
        new() { Time = 0.0F, R = 40, G = 55, B = 110, Ambient = 0.04F },
        new() { Time = 0.25F, R = 255, G = 170, B = 120, Ambient = 0.03F },
        new() { Time = 0.5F, R = 255, G = 255, B = 255, Ambient = 0.02F },
        new() { Time = 0.75F, R = 255, G = 150, B = 90, Ambient = 0.03F }
    ];

    private readonly Queue<int> _skyQueue = [];
    private readonly Queue<int> _blockQueue = [];
    private readonly ConditionalWeakTable<Chunk, ChunkLightCache> _chunkLightCaches = new();

    private sealed class ChunkLightCache
    {
        public long Version { get; set; } = -1;
        public TileLightInfo[] Ground { get; } = new TileLightInfo[EngineConstant.ChunkTileCount];
        public TileLightInfo[] Decoration { get; } = new TileLightInfo[EngineConstant.ChunkTileCount];
        public TileLightInfo[] Background { get; } = new TileLightInfo[EngineConstant.ChunkTileCount];
    }

    private int _originX;
    private int _originY;
    private int _width;
    private int _height;

    private byte[] _opacity = [];
    private bool[] _openSky = [];
    private byte[] _cost = [];
    private byte[] _skyRed = [];
    private byte[] _skyGreen = [];
    private byte[] _skyBlue = [];
    private byte[] _blockRed = [];
    private byte[] _blockGreen = [];
    private byte[] _blockBlue = [];

    private LightFrameSnapshot _bufferA = new();
    private LightFrameSnapshot _bufferB = new();
    private long _version;

    /// <summary>
    /// <para>Timing of the most recent rebuild phases, for the debug panel.</para>
    /// <para>最近一次重算各阶段的耗时，供调试面板使用。</para>
    /// </summary>
    public double LastFillMilliseconds { get; private set; }

    public double LastSkyMilliseconds { get; private set; }

    public double LastPropagateMilliseconds { get; private set; }

    public double LastWriteMilliseconds { get; private set; }

    /// <summary>
    /// <para>Build a light frame for the given world window.</para>
    /// <para>为给定的世界窗口构建一帧光照。</para>
    /// </summary>
    public LightFrameSnapshot Build(
        WorldContext world,
        TerrainSurfaceSampler surface,
        DimensionLightingResource lighting,
        float timeOfDay,
        float timeSeconds,
        IReadOnlyList<LightSource> dynamicSources,
        LightFrameSnapshot published,
        float minimumAmbient,
        int originX,
        int originY,
        int width,
        int height)
    {
        Prepare(originX, originY, width, height);

        var write = ReferenceEquals(published, _bufferA) ? _bufferB : _bufferA;
        if (write.Pixels.Length < _width * _height * 4)
        {
            write.Pixels = new byte[_width * _height * 4];
        }

        if (write.GameplayPixels.Length < _width * _height * 4)
        {
            write.GameplayPixels = new byte[_width * _height * 4];
        }

        var phaseStart = Stopwatch.GetTimestamp();
        Clear();
        FillCells(world, surface, timeSeconds);
        MarkOpenSky();
        SeedDynamic(world, dynamicSources, timeSeconds);
        LastFillMilliseconds = Stopwatch.GetElapsedTime(phaseStart).TotalMilliseconds;

        var sky = SampleSky(lighting, timeOfDay);
        var ambient = System.MathF.Max(sky.Ambient, System.Math.Clamp(minimumAmbient, 0.0F, 1.0F));

        phaseStart = Stopwatch.GetTimestamp();
        if (lighting.SkyLightEnabled)
        {
            SeedSky(world, surface, sky);
            PropagateSky();
        }

        LastSkyMilliseconds = Stopwatch.GetElapsedTime(phaseStart).TotalMilliseconds;

        phaseStart = Stopwatch.GetTimestamp();
        PropagateBlock();
        LastPropagateMilliseconds = Stopwatch.GetElapsedTime(phaseStart).TotalMilliseconds;

        phaseStart = Stopwatch.GetTimestamp();
        WritePixels(write.Pixels, write.GameplayPixels, ambient);
        LastWriteMilliseconds = Stopwatch.GetElapsedTime(phaseStart).TotalMilliseconds;

        write.OriginTileX = _originX;
        write.OriginTileY = _originY;
        write.WidthTiles = _width;
        write.HeightTiles = _height;
        write.Version = ++_version;
        return write;
    }

    private void Prepare(int originX, int originY, int width, int height)
    {
        width = System.Math.Max(0, width);
        height = System.Math.Max(0, height);
        var cellCount = width * height;
        var changed = width != _width || height != _height ||
                      _bufferA.Pixels.Length != cellCount * 4 || _bufferB.Pixels.Length != cellCount * 4 ||
                      _bufferA.GameplayPixels.Length != cellCount * 4 ||
                      _bufferB.GameplayPixels.Length != cellCount * 4;

        _originX = originX;
        _originY = originY;
        _width = width;
        _height = height;

        if (!changed)
        {
            return;
        }

        _opacity = new byte[cellCount];
        _openSky = new bool[cellCount];
        _cost = new byte[cellCount];
        _skyRed = new byte[cellCount];
        _skyGreen = new byte[cellCount];
        _skyBlue = new byte[cellCount];
        _blockRed = new byte[cellCount];
        _blockGreen = new byte[cellCount];
        _blockBlue = new byte[cellCount];
        _bufferA = new LightFrameSnapshot
        {
            Pixels = new byte[cellCount * 4],
            GameplayPixels = new byte[cellCount * 4]
        };
        _bufferB = new LightFrameSnapshot
        {
            Pixels = new byte[cellCount * 4],
            GameplayPixels = new byte[cellCount * 4]
        };
    }

    private void Clear()
    {
        System.Array.Clear(_opacity, 0, _opacity.Length);
        System.Array.Clear(_openSky, 0, _openSky.Length);
        System.Array.Clear(_cost, 0, _cost.Length);
        System.Array.Clear(_skyRed, 0, _skyRed.Length);
        System.Array.Clear(_skyGreen, 0, _skyGreen.Length);
        System.Array.Clear(_skyBlue, 0, _skyBlue.Length);
        System.Array.Clear(_blockRed, 0, _blockRed.Length);
        System.Array.Clear(_blockGreen, 0, _blockGreen.Length);
        System.Array.Clear(_blockBlue, 0, _blockBlue.Length);
        _skyQueue.Clear();
        _blockQueue.Clear();
    }

    private void FillCells(WorldContext world, TerrainSurfaceSampler surface, float timeSeconds)
    {
        var minChunk = new TileVector(_originX, _originY).ToChunkVertex();
        var maxChunk = new TileVector(_originX + _width - 1, _originY + _height - 1).ToChunkVertex();
        var gridRight = _originX + _width - 1;
        var gridTop = _originY + _height - 1;

        for (var chunkX = minChunk.X; chunkX <= maxChunk.X; chunkX += EngineConstant.ChunkEdgeTiles)
        {
            for (var chunkY = minChunk.Y; chunkY <= maxChunk.Y; chunkY += EngineConstant.ChunkEdgeTiles)
            {
                var chunk = world.GetChunk(new ChunkVertexVector(chunkX, chunkY));
                var localMinX = System.Math.Max(0, _originX - chunkX);
                var localMaxX = System.Math.Min(EngineConstant.ChunkEdgeTiles - 1, gridRight - chunkX);
                var localMinY = System.Math.Max(0, _originY - chunkY);
                var localMaxY = System.Math.Min(EngineConstant.ChunkEdgeTiles - 1, gridTop - chunkY);
                if (localMinX > localMaxX || localMinY > localMaxY)
                {
                    continue;
                }

                var groundSpan = chunk == null
                    ? System.ReadOnlySpan<TileStatus>.Empty
                    : chunk.GetTileStatusSpan(TileLayerTypes.Ground);
                var decorationSpan = chunk == null
                    ? System.ReadOnlySpan<TileStatus>.Empty
                    : chunk.GetTileStatusSpan(TileLayerTypes.BackgroundDecoration);
                var backgroundSpan = chunk == null
                    ? System.ReadOnlySpan<TileStatus>.Empty
                    : chunk.GetTileStatusSpan(TileLayerTypes.BackGroud);
                var lightCache = chunk == null
                    ? null
                    : GetChunkLightCache(chunk, groundSpan, decorationSpan, backgroundSpan);

                for (var localY = localMinY; localY <= localMaxY; localY++)
                {
                    var tileY = chunkY + localY;
                    if (tileY < 0 || tileY >= world.WorldSettings.Height)
                    {
                        continue;
                    }

                    var gy = tileY - _originY;
                    for (var localX = localMinX; localX <= localMaxX; localX++)
                    {
                        var tileX = chunkX + localX;
                        if (tileX < world.WorldMinTileX || tileX > world.WorldMaxTileX)
                        {
                            continue;
                        }

                        var gx = tileX - _originX;
                        var index = gy * _width + gx;
                        if (chunk == null)
                        {
                            // The chunk is not loaded. Treat the original terrain as solid
                            // so caves are not lit by a missing world above them.
                            var originalSurface = surface.GetSurfaceHeight(tileX);
                            var opacity = tileY <= originalSurface ? MaxLevel : 0;
                            _opacity[index] = (byte)opacity;
                            _cost[index] = opacity >= MaxLevel ? (byte)0 : (byte)1;
                            continue;
                        }

                        var chunkIndex = localY * EngineConstant.ChunkEdgeTiles + localX;
                        var ground = groundSpan[chunkIndex];
                        var decoration = decorationSpan[chunkIndex];
                        var background = backgroundSpan[chunkIndex];
                        var groundInfo = lightCache!.Ground[chunkIndex];
                        var decorationInfo = lightCache.Decoration[chunkIndex];
                        var backgroundInfo = lightCache.Background[chunkIndex];
                        var cellOpacity = System.Math.Max(groundInfo.Opacity,
                            System.Math.Max(decorationInfo.Opacity, backgroundInfo.Opacity));
                        _opacity[index] = (byte)cellOpacity;
                        _cost[index] = cellOpacity >= MaxLevel ? (byte)0 : (byte)(1 + cellOpacity / 5);

                        var groundOpaque = groundInfo.Opacity >= MaxLevel;
                        SeedLayer(ground, TileLayerTypes.Ground, groundInfo, tileX, tileY, false, timeSeconds);
                        SeedLayer(decoration, TileLayerTypes.BackgroundDecoration, decorationInfo, tileX,
                            tileY, groundOpaque, timeSeconds);
                        SeedLayer(background, TileLayerTypes.BackGroud, backgroundInfo, tileX, tileY,
                            groundOpaque, timeSeconds);
                    }
                }
            }
        }
    }

    /// <summary>
    /// <para>
    /// Mark cells above the highest blocking tile in each column as open sky. The light
    /// composite leaves these cells untouched so the visible sky gradient, sun, moon and
    /// stars are not darkened a second time by the world light map.
    /// </para>
    /// <para>
    /// 把每列最高遮挡瓦片之上的格子标记为开阔天空。光照合成不处理这些格子，避免可见天空
    /// 渐变、太阳、月亮和星星被世界光照图再次压暗。
    /// </para>
    /// </summary>
    private void MarkOpenSky()
    {
        for (var gx = 0; gx < _width; gx++)
        {
            for (var gy = _height - 1; gy >= 0; gy--)
            {
                var index = gy * _width + gx;
                if (_opacity[index] > 0)
                {
                    break;
                }

                _openSky[index] = true;
            }
        }
    }

    private ChunkLightCache GetChunkLightCache(Chunk chunk, ReadOnlySpan<TileStatus> ground,
        ReadOnlySpan<TileStatus> decoration, ReadOnlySpan<TileStatus> background)
    {
        if (_chunkLightCaches.TryGetValue(chunk, out var cache) && cache.Version == chunk.Version)
        {
            return cache;
        }

        if (cache == null)
        {
            cache = new ChunkLightCache();
            _chunkLightCaches.Add(chunk, cache);
        }

        cache.Version = chunk.Version;
        for (var index = 0; index < EngineConstant.ChunkTileCount; index++)
        {
            cache.Ground[index] = GetInfo(ground[index]);
            cache.Decoration[index] = GetInfo(decoration[index]);
            cache.Background[index] = GetInfo(background[index]);
        }

        return cache;
    }

    private TileLightInfo GetInfo(TileStatus? status)
    {
        return status?.TileResource is { } tileResource
            ? tileResolver.GetInfo(tileResource)
            : TileLightInfo.Empty;
    }

    private void SeedLayer(TileStatus? status, TileLayerTypes layer, TileLightInfo info, int tileX,
        int tileY, bool groundOpaque, float timeSeconds)
    {
        if (status?.TileResource == null || !info.Light.IsEmitting)
        {
            return;
        }

        if (layer != TileLayerTypes.Ground && groundOpaque)
        {
            return;
        }

        if (status.IsLargeTilePart &&
            (status.LargeTileOrigin.X != tileX || status.LargeTileOrigin.Y != tileY))
        {
            return;
        }

        SeedBlock(tileX, tileY, info.Light, timeSeconds, PhaseFor(tileX, tileY));
    }

    private void SeedDynamic(WorldContext world, IReadOnlyList<LightSource> sources,
        float timeSeconds)
    {
        foreach (var source in sources)
        {
            if (!world.IsTileInsideWorld(new TileVector(source.TileX, source.TileY)))
            {
                continue;
            }

            SeedBlock(source.TileX, source.TileY, source.Light, timeSeconds, source.Phase);
        }
    }

    private void SeedBlock(int tileX, int tileY, ResolvedLightEmission light, float timeSeconds,
        float phase)
    {
        var level = light.Level;
        if (level <= 0)
        {
            return;
        }

        var flickerFactor = 1.0F;
        if (light.Flicker > 0.0F)
        {
            var wave = 0.5F + 0.5F * System.MathF.Sin(timeSeconds * light.FlickerSpeed + phase);
            flickerFactor = 1.0F - light.Flicker + light.Flicker * wave;
        }

        // Propagate each color channel independently. A dim wide light therefore
        // contributes a low level in every channel and cannot suppress a brighter
        // short-range light, while overlapping colored lights blend per channel.
        var red = ToLevel(level * light.Red * flickerFactor);
        var green = ToLevel(level * light.Green * flickerFactor);
        var blue = ToLevel(level * light.Blue * flickerFactor);
        if (red == 0 && green == 0 && blue == 0)
        {
            return;
        }

        var gx = tileX - _originX;
        var gy = tileY - _originY;
        if (gx < 0 || gx >= _width || gy < 0 || gy >= _height)
        {
            return;
        }

        var index = gy * _width + gx;
        var changed = false;
        if (red > _blockRed[index])
        {
            _blockRed[index] = red;
            changed = true;
        }

        if (green > _blockGreen[index])
        {
            _blockGreen[index] = green;
            changed = true;
        }

        if (blue > _blockBlue[index])
        {
            _blockBlue[index] = blue;
            changed = true;
        }

        if (changed)
        {
            _blockQueue.Enqueue(index);
        }
    }

    private void SeedSky(WorldContext world, TerrainSurfaceSampler surface, SkySample sky)
    {
        var red = ToLevel(sky.Red * MaxLevel);
        var green = ToLevel(sky.Green * MaxLevel);
        var blue = ToLevel(sky.Blue * MaxLevel);
        if (red == 0 && green == 0 && blue == 0)
        {
            return;
        }

        var gridTop = _originY + _height - 1;
        for (var gx = 0; gx < _width; gx++)
        {
            var tileX = _originX + gx;
            var originalSurface = surface.GetSurfaceHeight(tileX);
            var scanTop = System.Math.Max(gridTop, originalSurface);
            var highestBlocking = int.MinValue;

            for (var tileY = scanTop; tileY >= _originY; tileY--)
            {
                // Any non-zero opacity stops the direct sky seed. Semi-transparent
                // cells still receive light through propagation, with extra cost.
                if (GetScanOpacity(world, surface, tileX, tileY, originalSurface, gx) > 0)
                {
                    highestBlocking = tileY;
                    break;
                }
            }

            var firstSkyY = highestBlocking == int.MinValue ? _originY : highestBlocking + 1;
            var startGy = System.Math.Max(0, firstSkyY - _originY);
            for (var gy = startGy; gy < _height; gy++)
            {
                var index = gy * _width + gx;
                var changed = false;
                if (red > _skyRed[index])
                {
                    _skyRed[index] = red;
                    changed = true;
                }

                if (green > _skyGreen[index])
                {
                    _skyGreen[index] = green;
                    changed = true;
                }

                if (blue > _skyBlue[index])
                {
                    _skyBlue[index] = blue;
                    changed = true;
                }

                if (changed)
                {
                    _skyQueue.Enqueue(index);
                }
            }
        }
    }

    private int GetScanOpacity(WorldContext world, TerrainSurfaceSampler surface, int tileX,
        int tileY, int originalSurface, int gx)
    {
        if (tileY >= _originY && tileY < _originY + _height)
        {
            return _opacity[(tileY - _originY) * _width + gx];
        }

        var tile = new TileVector(tileX, tileY);
        if (!world.IsTileInsideWorld(tile))
        {
            return MaxLevel;
        }

        var ground = world.GetTileStatus(tile, TileLayerTypes.Ground);
        var decoration = world.GetTileStatus(tile, TileLayerTypes.BackgroundDecoration);
        var background = world.GetTileStatus(tile, TileLayerTypes.BackGroud);
        if (ground == null && decoration == null && background == null)
        {
            return tileY <= originalSurface ? MaxLevel : 0;
        }

        return System.Math.Max(GetInfo(ground).Opacity,
            System.Math.Max(GetInfo(decoration).Opacity, GetInfo(background).Opacity));
    }

    private void PropagateSky()
    {
        while (_skyQueue.Count > 0)
        {
            var index = _skyQueue.Dequeue();
            var red = _skyRed[index];
            var green = _skyGreen[index];
            var blue = _skyBlue[index];
            if (red <= 0 && green <= 0 && blue <= 0)
            {
                continue;
            }

            var x = index % _width;
            var y = index / _width;
            if (x > 0)
            {
                RelaxSky(index - 1, red, green, blue, false);
            }

            if (x + 1 < _width)
            {
                RelaxSky(index + 1, red, green, blue, false);
            }

            if (y > 0)
            {
                // Lower world rows have smaller grid Y values. Sky light travels
                // downward without decay through fully transparent cells.
                RelaxSky(index - _width, red, green, blue, true);
            }

            if (y + 1 < _height)
            {
                RelaxSky(index + _width, red, green, blue, false);
            }
        }
    }

    private void RelaxSky(int neighbor, int red, int green, int blue, bool downward)
    {
        var opacity = _opacity[neighbor];
        if (opacity >= MaxLevel)
        {
            return;
        }

        var cost = downward && opacity == 0 ? 0 : _cost[neighbor];
        var nextRed = System.Math.Max(0, red - cost);
        var nextGreen = System.Math.Max(0, green - cost);
        var nextBlue = System.Math.Max(0, blue - cost);
        var changed = false;
        if (nextRed > _skyRed[neighbor])
        {
            _skyRed[neighbor] = (byte)nextRed;
            changed = true;
        }

        if (nextGreen > _skyGreen[neighbor])
        {
            _skyGreen[neighbor] = (byte)nextGreen;
            changed = true;
        }

        if (nextBlue > _skyBlue[neighbor])
        {
            _skyBlue[neighbor] = (byte)nextBlue;
            changed = true;
        }

        if (changed)
        {
            _skyQueue.Enqueue(neighbor);
        }
    }

    private void PropagateBlock()
    {
        while (_blockQueue.Count > 0)
        {
            var index = _blockQueue.Dequeue();
            var red = _blockRed[index];
            var green = _blockGreen[index];
            var blue = _blockBlue[index];
            if (red <= 1 && green <= 1 && blue <= 1)
            {
                continue;
            }

            var x = index % _width;
            var y = index / _width;
            if (x > 0)
            {
                RelaxBlock(index - 1, red, green, blue);
            }

            if (x + 1 < _width)
            {
                RelaxBlock(index + 1, red, green, blue);
            }

            if (y > 0)
            {
                RelaxBlock(index - _width, red, green, blue);
            }

            if (y + 1 < _height)
            {
                RelaxBlock(index + _width, red, green, blue);
            }
        }
    }

    private void RelaxBlock(int neighbor, int red, int green, int blue)
    {
        if (_opacity[neighbor] >= MaxLevel)
        {
            return;
        }

        var cost = _cost[neighbor];
        var nextRed = System.Math.Max(0, red - cost);
        var nextGreen = System.Math.Max(0, green - cost);
        var nextBlue = System.Math.Max(0, blue - cost);
        var changed = false;
        if (nextRed > _blockRed[neighbor])
        {
            _blockRed[neighbor] = (byte)nextRed;
            changed = true;
        }

        if (nextGreen > _blockGreen[neighbor])
        {
            _blockGreen[neighbor] = (byte)nextGreen;
            changed = true;
        }

        if (nextBlue > _blockBlue[neighbor])
        {
            _blockBlue[neighbor] = (byte)nextBlue;
            changed = true;
        }

        if (changed)
        {
            _blockQueue.Enqueue(neighbor);
        }
    }

    private void WritePixels(byte[] pixels, byte[] gameplayPixels, float ambient)
    {
        // Grid row 0 is the bottom world row, but texture row 0 is the top row.
        for (var gy = 0; gy < _height; gy++)
        {
            var pixelRow = _height - 1 - gy;
            for (var gx = 0; gx < _width; gx++)
            {
                var index = gy * _width + gx;
                var offset = (pixelRow * _width + gx) * 4;
                var red = System.Math.Max(_skyRed[index], _blockRed[index]) / (float)MaxLevel;
                var green = System.Math.Max(_skyGreen[index], _blockGreen[index]) / (float)MaxLevel;
                var blue = System.Math.Max(_skyBlue[index], _blockBlue[index]) / (float)MaxLevel;
                var redByte = ToByte(System.MathF.Max(red, ambient));
                var greenByte = ToByte(System.MathF.Max(green, ambient));
                var blueByte = ToByte(System.MathF.Max(blue, ambient));

                gameplayPixels[offset] = redByte;
                gameplayPixels[offset + 1] = greenByte;
                gameplayPixels[offset + 2] = blueByte;
                gameplayPixels[offset + 3] = 255;

                if (_openSky[index])
                {
                    pixels[offset] = 255;
                    pixels[offset + 1] = 255;
                    pixels[offset + 2] = 255;
                    pixels[offset + 3] = 255;
                    continue;
                }

                pixels[offset] = redByte;
                pixels[offset + 1] = greenByte;
                pixels[offset + 2] = blueByte;
                pixels[offset + 3] = 255;
            }
        }
    }

    private static byte ToByte(float value)
    {
        return (byte)System.Math.Clamp((int)System.MathF.Round(value * 255.0F), 0, 255);
    }

    private static byte ToLevel(float value)
    {
        return (byte)System.Math.Clamp((int)System.MathF.Round(value), 0, MaxLevel);
    }

    private static float PhaseFor(int tileX, int tileY)
    {
        var hash = (uint)(tileX * 73856093) ^ (uint)(tileY * 19349663);
        return (hash & 0xFFFF) / 65535.0F * System.MathF.Tau;
    }

    private static SkySample SampleSky(DimensionLightingResource lighting, float timeOfDay)
    {
        var configuredFrames = lighting.Sky;
        IReadOnlyList<SkyLightKeyframeResource> frames =
            configuredFrames is { Count: > 0 } ? configuredFrames : DefaultSky;

        var time = timeOfDay % 1.0F;
        if (time < 0.0F)
        {
            time += 1.0F;
        }

        SkyLightKeyframeResource? before = null;
        SkyLightKeyframeResource? after = null;
        var beforeTime = 0.0F;
        var afterTime = 0.0F;
        foreach (var frame in frames)
        {
            var frameTime = NormalizeTime(frame.Time);
            if (frameTime <= time && (before == null || frameTime > beforeTime))
            {
                before = frame;
                beforeTime = frameTime;
            }

            if (frameTime >= time && (after == null || frameTime < afterTime))
            {
                after = frame;
                afterTime = frameTime;
            }
        }

        if (before == null)
        {
            before = frames[^1];
            beforeTime = NormalizeTime(before.Time) - 1.0F;
        }

        if (after == null)
        {
            after = frames[0];
            afterTime = NormalizeTime(after.Time) + 1.0F;
        }

        var factor = afterTime <= beforeTime
            ? 0.0F
            : System.Math.Clamp((time - beforeTime) / (afterTime - beforeTime), 0.0F, 1.0F);
        return new SkySample(
            Lerp(before.R, after.R, factor) / 255.0F,
            Lerp(before.G, after.G, factor) / 255.0F,
            Lerp(before.B, after.B, factor) / 255.0F,
            Lerp(before.Ambient, after.Ambient, factor));
    }

    private static float NormalizeTime(float time)
    {
        var normalized = time % 1.0F;
        return normalized < 0.0F ? normalized + 1.0F : normalized;
    }

    private static float Lerp(float from, float to, float factor)
    {
        return from + (to - from) * factor;
    }

    private readonly record struct SkySample(float Red, float Green, float Blue, float Ambient);
}
