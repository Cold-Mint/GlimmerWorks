using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.World.Tile;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>A tile produced by a structure generator. The position is relative to the structure origin.</para>
/// <para>结构生成器产出的瓦片。位置相对于结构原点。</para>
/// </summary>
public readonly record struct StructureTile(int X, int Y, TileLayerTypes Layer, ResourceRef Tile);

/// <summary>
/// <para>A structure tile resolved to an absolute world tile position.</para>
/// <para>已经换算到世界绝对瓦片坐标的结构瓦片。</para>
/// </summary>
public readonly record struct StructurePlacement(TileVector Position, TileLayerTypes Layer, ResourceRef Tile);
