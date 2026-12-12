using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Noise;

namespace GlimmerWorks.Game.World.Lighting;

/// <summary>
/// <para>
/// Approximates the original terrain surface height for each column. It is used to
/// decide whether an unloaded chunk above the light grid should be treated as sky or
/// as solid rock.
/// </para>
/// <para>
/// 近似计算每列的原始地表高度。用于判断光照网格上方未加载的区块应按空气还是岩石处理。
/// </para>
/// </summary>
public sealed class TerrainSurfaceSampler
{
    private readonly NoiseSampler? _elevation;
    private readonly int _height;
    private readonly float _minPeakRatio;
    private readonly float _maxPeakRatio;
    private readonly Dictionary<int, int> _cache = [];

    public TerrainSurfaceSampler(GlimmerWorks.Engine.AppContext appContext,
        DimensionResource dimension, WorldSettings settings)
    {
        _height = System.Math.Max(1, settings.Height);
        _minPeakRatio = dimension.MinPeakRatio;
        _maxPeakRatio = System.Math.Max(dimension.MinPeakRatio, dimension.MaxPeakRatio);

        var noise = appContext.DataRepository.Get<NoiseResource>(dimension.ElevationNoise);
        if (noise != null)
        {
            _elevation = NoiseSampler.Create(noise, settings.Seed);
        }
    }

    /// <summary>
    /// <para>Get the approximated original surface height of a world column.</para>
    /// <para>获取世界某一列的近似原始地表高度。</para>
    /// </summary>
    public int GetSurfaceHeight(int tileX)
    {
        if (_cache.TryGetValue(tileX, out var cached))
        {
            return cached;
        }

        var ratio = _elevation?.SampleNormalized(tileX, 0.0F) ?? 0.5F;
        var surface = (int)(_height * _minPeakRatio +
                            _height * (_maxPeakRatio - _minPeakRatio) * ratio);
        surface = System.Math.Clamp(surface, 0, _height - 1);
        _cache[tileX] = surface;
        return surface;
    }
}
