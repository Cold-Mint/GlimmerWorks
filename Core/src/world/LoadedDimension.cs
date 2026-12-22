using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Core.World.Ecs.terrains;

namespace GlimmerWorks.Core.World;

/// <summary>
/// <para>LoadedDimension</para>
/// <para>加载的维度</para>
/// </summary>
public class LoadedDimension
{
    public EntityManager EntityManager { get; }

    /// <summary>
    /// <para>Active chunk vertex coordinates</para>
    /// <para>活跃的区块顶点坐标</para>
    /// </summary>
    public HashSet<ChunkVertexVector> ChunkVertexHashSet { get; } = [];

    /// <summary>
    /// <para>Active terrain vertex coordinates</para>
    /// <para>活跃的地形顶点坐标</para>
    /// </summary>
    public HashSet<TerrainVertexVector> TerrainVertexVectors { get; } = [];

    /// <summary>
    /// <para>Holds a terrain list within the dimension</para>
    /// <para>维度内持有地形列表</para>
    /// </summary>
    private List<Terrain> _terrains = [];

    /// <summary>
    /// <para>DimensionResource</para>
    /// <para>维度资源</para>
    /// </summary>
    private DimensionResource DimensionResource { get; }

    internal LoadedDimension(DimensionResource dimensionResource)
    {
        DimensionResource = dimensionResource;
        EntityManager = new EntityManager(this);
    }

    /// <summary>
    /// <para>LoadChunk</para>
    /// <para>加载区块</para>
    /// </summary>
    /// <param name="chunkVertexVector"></param>
    public void LoadChunk(ChunkVertexVector chunkVertexVector)
    {
        chunkVertexVector.ToTerrainVertex();
    }
}