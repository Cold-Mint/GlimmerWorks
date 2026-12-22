using System.Numerics;

namespace GlimmerWorks.Core.Math;

/// <summary>
/// <para>Conversions between tile, chunk and terrain-set coordinates.</para>
/// <para>瓦片、区块和地形集合坐标之间的转换。</para>
/// </summary>
/// <remarks>
/// <para>
/// Tile and vertex vectors use world tile coordinates. Relative vectors are local
/// offsets in the range [0, ChunkEdgeTiles) or [0, TerrainSetEdgeTiles).
/// </para>
/// <para>
/// TileVector 和 VertexVector 使用世界瓦片坐标；RelativeVector 是局部偏移，
/// 范围分别是 [0, ChunkEdgeTiles) 和 [0, TerrainSetEdgeTiles)。
/// </para>
/// </remarks>
public static class CoordinateConverter
{
    private const int ChunkMask = Constant.ChunkEdgeTiles - 1;
    private const int TerrainMask = Constant.TerrainSetEdgeTiles - 1;

    // ---------------------------------------------------------------------
    // TileVector -> other coordinates
    // ---------------------------------------------------------------------

    /// <summary>
    /// <para>Get the bottom-left vertex of the chunk containing the tile.</para>
    /// <para>获取包含该瓦片的区块左下角顶点。</para>
    /// </summary>
    public static ChunkVertexVector ToChunkVertex(this TileVector tile) =>
        new(FloorToChunk(tile.X), FloorToChunk(tile.Y));

    /// <summary>
    /// <para>Get the tile offset inside its chunk.</para>
    /// <para>获取该瓦片在其区块内的局部坐标。</para>
    /// </summary>
    public static ChunkRelativeVector ToChunkRelative(this TileVector tile) =>
        new(ChunkLocal(tile.X), ChunkLocal(tile.Y));

    /// <summary>
    /// <para>Get the bottom-left vertex of the terrain set containing the tile.</para>
    /// <para>获取包含该瓦片的地形集合左下角顶点。</para>
    /// </summary>
    public static TerrainVertexVector ToTerrainVertex(this TileVector tile) =>
        new(FloorToTerrainSet(tile.X), FloorToTerrainSet(tile.Y));

    /// <summary>
    /// <para>Get the tile offset inside its terrain set.</para>
    /// <para>获取该瓦片在其地形集合内的局部坐标。</para>
    /// </summary>
    public static TerrainRelativeVector ToTerrainRelative(this TileVector tile) =>
        new(TerrainLocal(tile.X), TerrainLocal(tile.Y));

    // ---------------------------------------------------------------------
    // ChunkVertexVector -> other coordinates
    // ---------------------------------------------------------------------

    /// <summary>
    /// <para>Get the bottom-left vertex of the terrain set containing the chunk.</para>
    /// <para>获取包含该区块的地形集合左下角顶点。</para>
    /// </summary>
    public static TerrainVertexVector ToTerrainVertex(this ChunkVertexVector chunk) =>
        new(FloorToTerrainSet(chunk.X), FloorToTerrainSet(chunk.Y));

    /// <summary>
    /// <para>Get the chunk's tile offset inside its terrain set.</para>
    /// <para>获取该区块在其地形集合内的瓦片偏移。</para>
    /// </summary>
    public static TerrainRelativeVector ToTerrainRelative(this ChunkVertexVector chunk) =>
        new(TerrainLocal(chunk.X), TerrainLocal(chunk.Y));

    // ---------------------------------------------------------------------
    // Local -> local
    // ---------------------------------------------------------------------

    /// <summary>
    /// <para>Convert a terrain-local tile offset to its chunk-local tile offset.</para>
    /// <para>把地形集合内的局部坐标转换为所在区块内的局部坐标。</para>
    /// </summary>
    public static ChunkRelativeVector ToChunkRelative(this TerrainRelativeVector local) =>
        new(local.X & ChunkMask, local.Y & ChunkMask);

    // ---------------------------------------------------------------------
    // Vertex + local -> TileVector
    // ---------------------------------------------------------------------

    /// <summary>
    /// <para>Rebuild a world tile from a chunk vertex and a chunk-local offset.</para>
    /// <para>由区块左下角和区块内局部坐标还原世界瓦片坐标。</para>
    /// </summary>
    public static TileVector ToTile(this ChunkVertexVector chunk, ChunkRelativeVector local) =>
        new(chunk.X + (int)local.X, chunk.Y + (int)local.Y);

    /// <summary>
    /// <para>Rebuild a world tile from a terrain-set vertex and a terrain-local offset.</para>
    /// <para>由地形集合左下角和地形集合内局部坐标还原世界瓦片坐标。</para>
    /// </summary>
    public static TileVector ToTile(this TerrainVertexVector terrain, TerrainRelativeVector local) =>
        new(terrain.X + (int)local.X, terrain.Y + (int)local.Y);

    // ---------------------------------------------------------------------
    // Combined conversions
    // ---------------------------------------------------------------------

    /// <summary>
    /// <para>Convert a chunk-local offset to the terrain-local offset of the same tile.</para>
    /// <para>把区块内局部坐标转换为同一瓦片在地形集合内的局部坐标。</para>
    /// </summary>
    public static TerrainRelativeVector ToTerrainRelative(
        this ChunkVertexVector chunk,
        ChunkRelativeVector local)
    {
        var offset = ToTerrainRelative(chunk);
        return new TerrainRelativeVector(offset.X + local.X, offset.Y + local.Y);
    }

    /// <summary>
    /// <para>Get the bottom-left vertex of the chunk containing a terrain-local tile.</para>
    /// <para>获取包含某个地形集合内瓦片的区块左下角顶点。</para>
    /// </summary>
    public static ChunkVertexVector ToChunkVertex(
        this TerrainVertexVector terrain,
        TerrainRelativeVector local) =>
        new(
            terrain.X + ((int)local.X & ~ChunkMask),
            terrain.Y + ((int)local.Y & ~ChunkMask));

    // ---------------------------------------------------------------------
    // Index helpers
    // ---------------------------------------------------------------------

    /// <summary>
    /// <para>Flat index of a chunk-local tile: <c>y * ChunkEdgeTiles + x</c>.</para>
    /// <para>区块内瓦片的扁平索引：<c>y * ChunkEdgeTiles + x</c>。</para>
    /// </summary>
    public static int ToChunkTileIndex(this ChunkRelativeVector local) =>
        (int)(local.Y * Constant.ChunkEdgeTiles + local.X);

    /// <summary>
    /// <para>Flat index of a tile inside its chunk.</para>
    /// <para>瓦片在其区块内的扁平索引。</para>
    /// </summary>
    public static int ToChunkTileIndex(this TileVector tile) =>
        ToChunkTileIndex(ToChunkRelative(tile));

    /// <summary>
    /// <para>Flat index of a terrain-local tile: <c>y * TerrainSetEdgeTiles + x</c>.</para>
    /// <para>地形集合内瓦片的扁平索引：<c>y * TerrainSetEdgeTiles + x</c>。</para>
    /// </summary>
    public static int ToTerrainTileIndex(this TerrainRelativeVector local) =>
        (int)(local.Y * Constant.TerrainSetEdgeTiles + local.X);

    /// <summary>
    /// <para>Flat index of a tile inside its terrain set.</para>
    /// <para>瓦片在其地形集合内的扁平索引。</para>
    /// </summary>
    public static int ToTerrainTileIndex(this TileVector tile) =>
        ToTerrainTileIndex(ToTerrainRelative(tile));

    /// <summary>
    /// <para>Index of the chunk inside its terrain set: <c>chunkY * TerrainSetEdgeChunks + chunkX</c>.</para>
    /// <para>区块在其地形集合内的槽位索引：<c>chunkY * TerrainSetEdgeChunks + chunkX</c>。</para>
    /// </summary>
    public static int ToTerrainChunkIndex(this ChunkVertexVector chunk)
    {
        var x = (chunk.X & TerrainMask) / Constant.ChunkEdgeTiles;
        var y = (chunk.Y & TerrainMask) / Constant.ChunkEdgeTiles;
        return y * Constant.TerrainSetEdgeChunks + x;
    }

    /// <summary>
    /// <para>Index of the chunk containing a world tile inside its terrain set.</para>
    /// <para>包含某个世界瓦片的区块在其地形集合内的槽位索引。</para>
    /// </summary>
    public static int ToTerrainChunkIndex(this TileVector tile) =>
        ToTerrainChunkIndex(ToChunkVertex(tile));

    /// <summary>
    /// <para>Index of the chunk containing a terrain-local tile.</para>
    /// <para>包含某个地形集合内瓦片的区块槽位索引。</para>
    /// </summary>
    public static int ToTerrainChunkIndex(this TerrainRelativeVector local)
    {
        var x = (int)(local.X / Constant.ChunkEdgeTiles);
        var y = (int)(local.Y / Constant.ChunkEdgeTiles);
        return y * Constant.TerrainSetEdgeChunks + x;
    }

    /// <summary>
    /// <para>Rebuild a chunk-local offset from its flat index.</para>
    /// <para>由扁平索引还原区块内局部坐标。</para>
    /// </summary>
    public static ChunkRelativeVector FromChunkTileIndex(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Constant.ChunkTileCount);
        return new ChunkRelativeVector(
            (uint)(index % Constant.ChunkEdgeTiles),
            (uint)(index / Constant.ChunkEdgeTiles));
    }

    /// <summary>
    /// <para>Rebuild a terrain-local tile offset from its flat index.</para>
    /// <para>由扁平索引还原地形集合内的局部坐标。</para>
    /// </summary>
    public static TerrainRelativeVector FromTerrainTileIndex(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Constant.TerrainSetTileCount);
        return new TerrainRelativeVector(
            (uint)(index % Constant.TerrainSetEdgeTiles),
            (uint)(index / Constant.TerrainSetEdgeTiles));
    }

    /// <summary>
    /// <para>Rebuild a world tile from a chunk vertex and a chunk-local flat index.</para>
    /// <para>由区块左下角和区块内扁平索引还原世界瓦片坐标。</para>
    /// </summary>
    public static TileVector ToTile(this ChunkVertexVector chunk, int chunkTileIndex) =>
        chunk.ToTile(FromChunkTileIndex(chunkTileIndex));

    /// <summary>
    /// <para>Rebuild a world tile from a terrain-set vertex and a terrain-local flat index.</para>
    /// <para>由地形集合左下角和地形集合内扁平索引还原世界瓦片坐标。</para>
    /// </summary>
    public static TileVector ToTile(this TerrainVertexVector terrain, int terrainTileIndex) =>
        terrain.ToTile(FromTerrainTileIndex(terrainTileIndex));

    // ---------------------------------------------------------------------
    // Screen / world conversions
    // ---------------------------------------------------------------------

    /// <summary>
    /// <para>Convert a screen-space pixel position to world-space pixels using the camera.</para>
    /// <para>使用相机把屏幕像素位置转换为世界空间像素位置。</para>
    /// </summary>
    public static Vector2 ScreenToWorld(Vector2 screenPosition, Vector2 viewSize,
        Vector2 cameraPosition, float cameraZoom)
    {
        var zoom = cameraZoom > 0.0001F ? cameraZoom : 1.0F;
        var worldX = cameraPosition.X + (screenPosition.X - viewSize.X * 0.5F) / zoom;
        // World Y points up while screen Y points down.
        // 世界坐标 Y 向上，屏幕坐标 Y 向下。
        var worldY = cameraPosition.Y - (screenPosition.Y - viewSize.Y * 0.5F) / zoom;
        return new Vector2(worldX, worldY);
    }

    /// <summary>
    /// <para>Convert a world-space pixel position to the tile containing it.</para>
    /// <para>把世界空间像素位置转换为其所在的瓦片坐标。</para>
    /// </summary>
    public static TileVector WorldToTile(Vector2 worldPosition)
    {
        return new TileVector(
            (int)MathF.Floor(worldPosition.X / Constant.TilePixelSize),
            (int)MathF.Floor(worldPosition.Y / Constant.TilePixelSize));
    }

    /// <summary>
    /// <para>Convert a screen-space pixel position directly to the tile under it.</para>
    /// <para>把屏幕空间像素位置直接转换为该位置下的瓦片坐标。</para>
    /// </summary>
    public static TileVector ScreenToTile(Vector2 screenPosition, Vector2 viewSize,
        Vector2 cameraPosition, float cameraZoom)
    {
        return WorldToTile(ScreenToWorld(screenPosition, viewSize, cameraPosition, cameraZoom));
    }

    /// <summary>
    /// <para>Given a rectangle, return the block vertices covered by this rectangle.</para>
    /// <para>传入一个矩形，返回这个矩形覆盖的区块顶点。</para>
    /// </summary>
    /// <param name="rect"></param>
    /// <param name="chunkVertexHashSet"></param>
    /// <returns></returns>
    public static void CoveredChunks(Rect rect, HashSet<ChunkVertexVector> chunkVertexHashSet)
    {
        chunkVertexHashSet.Clear();
        if (rect.W <= 0 || rect.H <= 0)
        {
            return;
        }

        var bottomLeftTile = new TileVector(rect.X, rect.Y);
        var topRightTile = new TileVector(rect.X + rect.W - 1, rect.Y + rect.H - 1);
        var bottomLeft = bottomLeftTile.ToChunkVertex();
        var upperRight = topRightTile.ToChunkVertex();
        for (var x = bottomLeft.X; x <= upperRight.X; x += Constant.ChunkEdgeTiles)
        {
            for (var y = bottomLeft.Y; y <= upperRight.Y; y += Constant.ChunkEdgeTiles)
            {
                chunkVertexHashSet.Add(new ChunkVertexVector(x, y));
            }
        }
    }

    /// <summary>
    /// <para>Accepts a rectangle and returns the terrain vertices covered by this rectangle.</para>
    /// <para>传入一个矩形，返回这个矩形覆盖的地形顶点。</para>
    /// </summary>
    /// <param name="terrainVertexHashSet"></param>
    /// <param name="rect"></param>
    /// <returns></returns>
    public static void CoveredTerrains(Rect rect, HashSet<TerrainVertexVector> terrainVertexHashSet)
    {
        terrainVertexHashSet.Clear();
        if (rect.W <= 0 || rect.H <= 0)
        {
            return;
        }

        var bottomLeftTile = new TileVector(rect.X, rect.Y);
        var topRightTile = new TileVector(rect.X + rect.W - 1, rect.Y + rect.H - 1);
        var bottomLeft = bottomLeftTile.ToTerrainVertex();
        var upperRight = topRightTile.ToTerrainVertex();
        for (var x = bottomLeft.X; x <= upperRight.X; x += Constant.TerrainSetEdgeTiles)
        {
            for (var y = bottomLeft.Y; y <= upperRight.Y; y += Constant.TerrainSetEdgeTiles)
            {
                terrainVertexHashSet.Add(new TerrainVertexVector(x, y));
            }
        }
    }

    // ---------------------------------------------------------------------
    // Bit-mask helpers
    // ---------------------------------------------------------------------

    // All shifts rely on ChunkEdgeTiles and TerrainSetEdgeTiles being powers of two.
    // 所有位运算都依赖 ChunkEdgeTiles 和 TerrainSetEdgeTiles 是 2 的幂。
    private static int FloorToChunk(int value) => value & ~ChunkMask;

    private static int FloorToTerrainSet(int value) => value & ~TerrainMask;

    private static uint ChunkLocal(int value) => (uint)(value & ChunkMask);

    private static uint TerrainLocal(int value) => (uint)(value & TerrainMask);
}