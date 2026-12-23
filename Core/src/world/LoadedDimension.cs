using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.World.Ecs;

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
    /// <para>DimensionManifest</para>
    /// <para>维度清单文件</para>
    /// </summary>
    public DimensionManifest DimensionManifest { get; }

    internal LoadedDimension(DimensionManifest dimensionManifest)
    {
        DimensionManifest = dimensionManifest;
        EntityManager = new EntityManager(this);
    }
}