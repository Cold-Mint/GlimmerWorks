using GlimmerWorks.Core.Math;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.World.Chunks;

public class ChunkManager
{
    private readonly Dictionary<ChunkVertexVector, Chunk> _chunks = [];
    private readonly LoadedDimension _loadedDimension;
    private readonly AppContext _appContext;
    private readonly HashSet<ChunkVertexVector> _activeChunk = [];

    internal ChunkManager(AppContext appContext, LoadedDimension loadedDimension)
    {
        _appContext = appContext;
        _loadedDimension = loadedDimension;
    }
    
    public void BeginTick()
    {
        _activeChunk.Clear();
    }

    /// <summary>
    /// <para>GetChunk</para>
    /// <para>获取区块</para>
    /// </summary>
    /// <param name="vertex"></param>
    /// <returns></returns>
    public Chunk LoadChunk(ChunkVertexVector vertex)
    {
        _activeChunk.Add(vertex);
        if (_chunks.TryGetValue(vertex, out var chunk))
        {
            return chunk;
        }

        var generatedChunk = ChunkGenerator.Generate(_appContext, vertex, _loadedDimension);
        _chunks[vertex] = generatedChunk;
        return generatedChunk;
    }

    /// <summary>
    /// <para>ContainsChunk</para>
    /// <para>包含某个区块</para>
    /// </summary>
    /// <param name="vertex"></param>
    /// <returns></returns>
    public bool ContainsChunk(ChunkVertexVector vertex)
    {
        return _chunks.ContainsKey(vertex);
    }
    
    /// <summary>
    /// <para>ClearInactiveChunk</para>
    /// <para>清理过期的区块</para>
    /// </summary>
    public void ClearInactiveChunk()
    {
        var inactiveTerrain = _chunks.Keys
            .Where(terrainVertexVector => !_activeChunk.Contains(terrainVertexVector))
            .ToList();
        foreach (var terrainVertexVector in inactiveTerrain)
        {
            _chunks.Remove(terrainVertexVector);
        }
    }
}