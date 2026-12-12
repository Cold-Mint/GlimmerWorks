using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Game.Graphics;

namespace GlimmerWorks.Game.World.Lighting;

/// <summary>
/// <para>The effective light and light opacity of one tile resource.</para>
/// <para>一个瓦片资源的有效光照与挡光值。</para>
/// </summary>
public readonly record struct TileLightInfo(ResolvedLightEmission Light, int Opacity)
{
    /// <summary>
    /// <para>A non-emitting, fully transparent tile.</para>
    /// <para>不发光且完全透光的瓦片。</para>
    /// </summary>
    public static TileLightInfo Empty => new(ResolvedLightEmission.None, 0);
}

/// <summary>
/// <para>
/// Resolves tile light emission and opacity once per <see cref="TileResource"/>.
/// A tile's explicit light wins; otherwise it inherits the strongest light from its
/// material layers.
/// </para>
/// <para>
/// 每个 <see cref="TileResource"/> 只解析一次光照与挡光值。瓦片显式光照优先，
/// 否则继承材质层中最强的光照。
/// </para>
/// </summary>
public sealed class TileLightResolver(GameAppContext appContext)
{
    private readonly Dictionary<TileResource, TileLightInfo> _cache = [];
    private TileResource? _lastTileResource;
    private TileLightInfo _lastInfo;

    /// <summary>
    /// <para>Get the cached light information for a tile resource.</para>
    /// <para>获取瓦片资源缓存的光照信息。</para>
    /// </summary>
    public TileLightInfo GetInfo(TileResource tileResource)
    {
        if (ReferenceEquals(tileResource, _lastTileResource))
        {
            return _lastInfo;
        }

        if (_cache.TryGetValue(tileResource, out var cached))
        {
            _lastTileResource = tileResource;
            _lastInfo = cached;
            return cached;
        }

        var info = Resolve(tileResource);
        _cache[tileResource] = info;
        _lastTileResource = tileResource;
        _lastInfo = info;
        return info;
    }

    private TileLightInfo Resolve(TileResource tileResource)
    {
        return new TileLightInfo(ResolveLight(tileResource), ResolveOpacity(tileResource));
    }

    private int ResolveOpacity(TileResource tileResource)
    {
        if (tileResource.LightOpacity >= 0)
        {
            return System.Math.Clamp(tileResource.LightOpacity, 0, LightEmissionDefinition.MaxLevel);
        }

        // Background walls and decorations do not block light by default.
        if (tileResource.TileLayerTypes != TileLayerTypes.Ground)
        {
            return 0;
        }

        // Platforms and other partially solid tiles do not block light by default.
        if (tileResource.EffectiveCollisionMask != TileCollisionMask.All)
        {
            return 0;
        }

        // Furniture and crafting stations are solid for collision but should not
        // turn a room dark. Data packs can still override this with light_opacity.
        if (!string.IsNullOrWhiteSpace(tileResource.Station.ResourceId))
        {
            return 0;
        }

        return LightEmissionDefinition.MaxLevel;
    }

    private ResolvedLightEmission ResolveLight(TileResource tileResource)
    {
        if (!string.IsNullOrWhiteSpace(tileResource.LightRef.ResourceId))
        {
            return LightDefinitionResolver.Resolve(appContext, tileResource.LightRef,
                tileResource.PackId, $"Tile '{tileResource.PackId}:{tileResource.ResourceId}'");
        }

        if (tileResource.Light.IsEmitting)
        {
            return tileResource.Light.Resolve();
        }

        if (tileResource.Light.IsDisabled)
        {
            return ResolvedLightEmission.None;
        }

        // range = -1 inherits from the material layers.
        var best = ResolvedLightEmission.None;
        foreach (var layer in tileResource.MaterialLayerList)
        {
            var result = appContext.AssetsPackManager.FindAsset<Material>(appContext, layer.Material);
            if (!result.Exist || result.Result == null)
            {
                continue;
            }

            var candidate = result.Result.Light;
            if (!candidate.IsEmitting)
            {
                continue;
            }

            if (candidate.Level > best.Level ||
                (candidate.Level == best.Level && candidate.Brightness > best.Brightness))
            {
                best = candidate;
            }
        }

        return best;
    }
}
