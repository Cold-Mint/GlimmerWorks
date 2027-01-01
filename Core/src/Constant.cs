namespace GlimmerWorks.Core;

public static class Constant
{
    /// <summary>
    /// <para>GameCode</para>
    /// <para>游戏版本代号</para>
    /// </summary>
    public const int GameCode = 4;

    /// <summary>
    /// <para>Pixel size of one tile in world space.</para>
    /// <para>一个瓦片在世界空间中的像素尺寸。</para>
    /// </summary>
    public const int TilePixelSize = 16;

    /// <summary>
    /// <para>Tiles along one edge of a chunk.</para>
    /// <para>一个区块的边长（瓦片数）。</para>
    /// </summary>
    public const int ChunkEdgeTiles = 16;

    /// <summary>
    /// <para>Total tiles in one chunk.</para>
    /// <para>一个区块内的瓦片总数。</para>
    /// </summary>
    public const int ChunkTileCount = ChunkEdgeTiles * ChunkEdgeTiles;

    /// <summary>
    /// <para>Chunks along one edge of a terrain set.</para>
    /// <para>地形集合的边长（区块数）。</para>
    /// </summary>
    public const int TerrainSetEdgeChunks = 16;


    /// <summary>
    /// <para>Tiles along one edge of a terrain set.</para>
    /// <para>地形集合的边长（瓦片数）。</para>
    /// </summary>
    public const int TerrainSetEdgeTiles = TerrainSetEdgeChunks * ChunkEdgeTiles;

    /// <summary>
    /// <para>Total tiles in one terrain set.</para>
    /// <para>一个地形集合内的瓦片总数。</para>
    /// </summary>
    public const int TerrainSetTileCount = TerrainSetEdgeTiles * TerrainSetEdgeTiles;

    /// <summary>
    /// <para>ArchiveManifestFileName</para>
    /// <para>存档清单文件名</para>
    /// </summary>
    public const string ArchiveManifestFileName = "manifest.bin";

    /// <summary>
    /// <para>Dimension folder name (inside the archive)</para>
    /// <para>维度文件夹名（存档内）</para>
    /// </summary>
    public const string DimensionFolderName = "dimensions";

    /// <summary>
    /// <para>DimensionManifestFileName</para>
    /// <para>维度清单文件</para>
    /// </summary>
    public const string DimensionManifestFileName = "dimensionManifest.bin";

    /// <summary>
    /// <para>CacheManifestFileName</para>
    /// <para>缓存的清单文件名</para>
    /// </summary>
    public const string CacheManifestFileName = "cacheManifest.bin";

    /// <summary>
    /// <para>Critical</para>
    /// <para>紧急任务</para>
    /// </summary>
    public const int BackgroundTaskScoreCritical = 12288;

    /// <summary>
    /// <para>High</para>
    /// <para>高优先级任务</para>
    /// </summary>
    public const int BackgroundTaskScoreHigh = 8192;

    /// <summary>
    /// <para>Normal</para>
    /// <para>普通优先级任务</para>
    /// </summary>
    public const int BackgroundTaskScoreNormal = 4096;

    /// <summary>
    /// <para>Low</para>
    /// <para>低优先级任务</para>
    /// </summary>
    public const int BackgroundTaskScoreLow = 0;

    /// <summary>
    /// <para>TicksPerSecond</para>
    /// <para>每秒Tick数</para>
    /// </summary>
    public const int TicksPerSecond = 25;

    /// <summary>
    /// <para>ConfigFileName</para>
    /// <para>配置文件名</para>
    /// </summary>
    public const string ConfigFileName = "config.toml";
}