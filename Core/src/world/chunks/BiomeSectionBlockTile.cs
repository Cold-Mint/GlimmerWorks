using GlimmerWorks.Core.Math;
using GlimmerWorks.Shared.Resources;

namespace GlimmerWorks.Core.World.Chunks;

/// <summary>
/// <para>生物群系块中的一个格子</para>
/// <para>BiomeBlockCell</para>
/// </summary>
public class BiomeBlockCell(
    ChunkRelativeVector ChunkRelativeVector)
{
    public ResourceRef? TileResourceRef { get; set; }
}