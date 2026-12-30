using GlimmerWorks.Core.World.Ecs;

namespace GlimmerWorks.Core.World.Chunks;

/// <summary>
/// <para>BiomeBlock</para>
/// <para>生物群系块</para>
/// </summary>
/// <remarks>
///<para>This class is used to isolate the scope of write operations during block generation, ensuring that each decorator can only read from and write to the current biome.</para>
///<para>这个类用于在区块生成时，隔离写操作的范围，使每个装饰器只能读写当前生物群系。</para>
/// </remarks>
public class BiomeBlock
{
    private readonly BiomeBlockCell[] _emptyBiomeBlockCells = [];
    private readonly Dictionary<TileLayerType, List<BiomeBlockCell>> _cells = [];

    /// <summary>
    /// <para>AddCell</para>
    /// <para>添加格子</para>
    /// </summary>
    /// <param name="tileLayerType"></param>
    /// <param name="cell"></param>
    public void AddCell(TileLayerType tileLayerType, BiomeBlockCell cell)
    {
        if (_cells.TryGetValue(tileLayerType, out var cells))
        {
            cells.Add(cell);
        }

        _cells[tileLayerType] = [cell];
    }

    /// <summary>
    /// <para>GetCells</para>
    /// <para>获取所有的格子</para>
    /// </summary>
    /// <returns></returns>
    public IReadOnlyList<BiomeBlockCell> GetCells(TileLayerType tileLayerType)
    {
        if (_cells.TryGetValue(tileLayerType, out var cells))
        {
            return cells;
        }

        return _emptyBiomeBlockCells;
    }
}