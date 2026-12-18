using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.Tile;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Tile;

/// <summary>
/// <para>
/// Immutable per-cell tile state. Change a tile by creating a new status with
/// <c>with</c> and writing it back through the chunk or dimension runtime.
/// </para>
/// <para>
/// 不可变的单格瓦片状态。修改瓦片时使用 <c>with</c> 创建新状态，并通过区块或维度运行时写回。
/// </para>
/// </summary>
public sealed record TileStatus
{
    public BiomeResource? BiomeResource { get; init; }

    /// <summary>
    /// <para>The clockwise orientation of this tile. Multi-cell tiles store the same value in every cell.</para>
    /// <para>该瓦片的顺时针方向。多格瓦片的每个格子保存相同值。</para>
    /// </summary>
    public TileRotation Rotation { get; init; } = TileRotation.Deg0;

    /// <summary>
    /// <para>The tile reference used while generating and decorating the chunk.</para>
    /// <para>区块生成与装饰阶段使用的瓦片引用。</para>
    /// </summary>
    public ResourceRef TileResourceRef { get; init; } = new();

    /// <summary>
    /// <para>The resolved tile resource. It is filled once at the end of chunk generation.</para>
    /// <para>解析后的瓦片资源。在区块生成最后阶段统一填充。</para>
    /// </summary>
    public TileResource? TileResource { get; init; }

    /// <summary>
    /// <para>The resolved per-side collision mask. It is filled together with <see cref="TileResource"/>.</para>
    /// <para>解析后的逐面碰撞掩码，与 <see cref="TileResource"/> 同时填充。</para>
    /// </summary>
    public TileCollisionMask CollisionMask { get; init; }

    /// <summary>
    /// <para>Whether this cell is part of a multi-cell tile.</para>
    /// <para>该格子是否属于一个多格瓦片。</para>
    /// </summary>
    public bool IsLargeTilePart { get; init; }

    /// <summary>
    /// <para>The bottom-left origin of the multi-cell tile that owns this cell.</para>
    /// <para>拥有该格子的多格瓦片左下角原点。</para>
    /// </summary>
    public TileVector LargeTileOrigin { get; init; }

    /// <summary>
    /// <para>Create a copy with an independently cloned tile resource reference.</para>
    /// <para>创建一个副本，并独立克隆其中的瓦片资源引用。</para>
    /// </summary>
    public TileStatus Copy()
    {
        return this with { TileResourceRef = TileResourceRef.Clone() };
    }
}
