using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.World.Tile;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>A generated structure. Tiles are stored sparsely, grouped by layer.</para>
/// <para>生成后的结构。瓦片按图层分组，并使用稀疏方式保存。</para>
/// </summary>
public sealed class Structure
{
    private readonly Dictionary<TileLayerTypes, Dictionary<TileVector, ResourceRef>> _layers = [];

    /// <summary>
    /// <para>Whether the structure contains no tiles.</para>
    /// <para>结构是否不包含任何瓦片。</para>
    /// </summary>
    public bool IsEmpty => _layers.Count == 0 || _layers.Values.All(static tiles => tiles.Count == 0);

    /// <summary>
    /// <para>Set one tile in a layer. Coordinates are relative to the structure origin.</para>
    /// <para>在指定图层写入一个瓦片。坐标相对于结构原点。</para>
    /// </summary>
    public void SetTile(TileLayerTypes layer, int x, int y, ResourceRef tile)
    {
        if (!layer.IsSingleLayer())
        {
            throw new ArgumentOutOfRangeException(nameof(layer), layer, "A structure tile must target exactly one layer.");
        }

        if (!_layers.TryGetValue(layer, out var tiles))
        {
            tiles = [];
            _layers[layer] = tiles;
        }

        tiles[new TileVector(x, y)] = tile;
    }

    /// <summary>
    /// <para>Get the sparse tile map of one layer, or <c>null</c> when the layer is empty.</para>
    /// <para>获取某个图层的稀疏瓦片表；该图层为空时返回 <c>null</c>。</para>
    /// </summary>
    public IReadOnlyDictionary<TileVector, ResourceRef>? GetLayer(TileLayerTypes layer)
    {
        return _layers.GetValueOrDefault(layer);
    }

    /// <summary>
    /// <para>Enumerate every tile in every layer.</para>
    /// <para>枚举所有图层中的所有瓦片。</para>
    /// </summary>
    public IEnumerable<StructureTile> EnumerateTiles()
    {
        foreach (var (layer, tiles) in _layers)
        {
            foreach (var (position, tile) in tiles)
            {
                yield return new StructureTile(position.X, position.Y, layer, tile);
            }
        }
    }
}
