using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Chunks;
using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Core.World.Terrains;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.World;

/// <summary>
/// <para>LoadedDimension</para>
/// <para>加载的维度</para>
/// </summary>
public class LoadedDimension
{
    public EntityManager EntityManager { get; }

    public DimensionNoiseField DimensionNoiseField { get; }

    /// <summary>
    /// <para>DimensionManifest</para>
    /// <para>维度清单文件</para>
    /// </summary>
    public DimensionManifest DimensionManifest { get; }

    /// <summary>
    /// <para>DimensionResource</para>
    /// <para>维度资源</para>
    /// </summary>
    public DimensionResource DimensionResource { get; }

    /// <summary>
    /// <para>BiomeResourceList</para>
    /// <para>生物群系列表</para>
    /// </summary>
    public List<BiomeResource> BiomeResourceList { get; } = [];

    private Rect _dimensionBorder;

    /// <summary>
    /// <para>DimensionBorder</para>
    /// <para>维度的边界</para>
    /// </summary>
    public Rect DimensionBorder => _dimensionBorder;

    /// <summary>
    /// <para>TerrainManager</para>
    /// <para>地形管理器</para>
    /// </summary>
    public TerrainManager TerrainManager { get; }

    public ChunkManager ChunkManager { get; }

    internal LoadedDimension(AppContext appContext, DimensionManifest dimensionManifest,
        DimensionResource dimensionResource)
    {
        DimensionManifest = dimensionManifest;
        _dimensionBorder = CalculationDimensionBorder();
        DimensionResource = dimensionResource;
        var biomeResourceSet = new HashSet<BiomeResource>();
        var dataRepository = appContext.DataRepository;
        foreach (var biomeResource in dimensionResource.BiomeList.Select(dataRepository.Get<BiomeResource>)
                     .OfType<BiomeResource>().Where(biomeResource => !biomeResourceSet.Contains(biomeResource)))
        {
            BiomeResourceList.Add(biomeResource);
            biomeResourceSet.Add(biomeResource);
        }

        EntityManager = new EntityManager(this);
        TerrainManager = new TerrainManager(this);
        ChunkManager = new ChunkManager(appContext, this);
        DimensionNoiseField = new DimensionNoiseField(dataRepository, this);
    }

    /// <summary>
    /// <para>UpdateDimensionBorder</para>
    /// <para>更新维度边界</para>
    /// </summary>
    public void UpdateDimensionBorder()
    {
        _dimensionBorder = CalculationDimensionBorder();
    }

    /// <summary>
    /// <para>CalculationDimensionBorder</para>
    /// <para>计算DimensionBorder</para>
    /// </summary>
    /// <returns></returns>
    private Rect CalculationDimensionBorder()
    {
        return new Rect
        {
            X = -DimensionManifest.Width / 2,
            Y = 0,
            W = DimensionManifest.Width,
            H = DimensionManifest.Height
        };
    }
}