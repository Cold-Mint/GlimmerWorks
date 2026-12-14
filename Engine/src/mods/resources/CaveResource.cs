using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.Mods;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// A large winding cave system that starts at the surface and descends toward the bottom
/// of the world. Cave paths are generated from a deterministic world-space grid, so they
/// can cross chunks while remaining stable for a seed.
/// </para>
/// <para>
/// 从地表延伸至世界深处的大型蜿蜒矿洞。矿洞路径由确定性的世界空间网格生成，因此可以跨越
/// 区块，并在同一种子下保持稳定。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("cave")]
public class CaveResource : Resource
{
    /// <summary>
    /// <para>Seed offset used by cave path shape and ore placement.</para>
    /// <para>矿洞路径形状与矿石分布使用的种子偏移。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("seed_offset")]
    public int SeedOffset { get; set; }

    /// <summary>
    /// <para>Horizontal spacing between surface cave entrances, in tiles.</para>
    /// <para>地表矿洞入口之间的水平间距（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("spacing_tiles")]
    public int SpacingTiles { get; set; } = 320;

    /// <summary>
    /// <para>Minimum path depth below the surface, in tiles.</para>
    /// <para>路径离开地表的最小深度（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("min_depth_tiles")]
    public int MinDepthTiles { get; set; } = 100;

    /// <summary>
    /// <para>Maximum path depth below the surface, in tiles.</para>
    /// <para>路径离开地表的最大深度（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_depth_tiles")]
    public int MaxDepthTiles { get; set; } = 260;

    /// <summary>
    /// <para>Base tunnel radius in tiles.</para>
    /// <para>主通道基础半径（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("radius_tiles")]
    public float RadiusTiles { get; set; } = 4.0F;

    /// <summary>
    /// <para>How far the main tunnel may wander left and right, in tiles.</para>
    /// <para>主通道左右摆动的最大幅度（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("horizontal_amplitude_tiles")]
    public float HorizontalAmplitudeTiles { get; set; } = 48.0F;

    /// <summary>
    /// <para>Length of one horizontal winding wave, in tiles of depth.</para>
    /// <para>一段水平摆动波的长度（按深度瓦片计）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("wave_length_tiles")]
    public float WaveLengthTiles { get; set; } = 56.0F;

    /// <summary>
    /// <para>Amplitude of the secondary fast wave, as a multiplier of the main amplitude.</para>
    /// <para>次级快速摆动振幅，相对于主振幅的倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("secondary_wave_amplitude_scale")]
    public float SecondaryWaveAmplitudeScale { get; set; } = 0.32F;

    /// <summary>
    /// <para>Length of the secondary fast wave, as a multiplier of the main wave length.</para>
    /// <para>次级快速摆动长度，相对于主波长的倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("secondary_wave_length_scale")]
    public float SecondaryWaveLengthScale { get; set; } = 0.43F;

    /// <summary>
    /// <para>Random radius variation of tunnel nodes in [0, 1].</para>
    /// <para>通道节点半径的随机变化范围，范围 [0, 1]。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("radius_variation")]
    public float RadiusVariation { get; set; } = 0.36F;

    /// <summary>
    /// <para>Radius multiplier at the surface entrance.</para>
    /// <para>地表入口处的半径倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("entrance_radius_multiplier")]
    public float EntranceRadiusMultiplier { get; set; } = 1.25F;

    /// <summary>
    /// <para>Number of side branches generated from the main tunnel.</para>
    /// <para>从主通道生成的侧支数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("branch_count")]
    public int BranchCount { get; set; } = 2;

    /// <summary>
    /// <para>Length of each side branch, in tiles.</para>
    /// <para>每条侧支的长度（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("branch_length_tiles")]
    public int BranchLengthTiles { get; set; } = 30;

    /// <summary>
    /// <para>Radius multiplier for side branches.</para>
    /// <para>侧支通道的半径倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("branch_radius_scale")]
    public float BranchRadiusScale { get; set; } = 0.62F;

    /// <summary>
    /// <para>Vertical descent of side branches per horizontal tile.</para>
    /// <para>侧支每水平移动一格时向下倾斜的格数。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("branch_descent_per_tile")]
    public float BranchDescentPerTile { get; set; } = 0.32F;

    /// <summary>
    /// <para>Number of large caverns along the main tunnel.</para>
    /// <para>主通道沿线的大型空腔数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cavern_count")]
    public int CavernCount { get; set; }

    /// <summary>
    /// <para>Minimum horizontal radius of large caverns, in tiles.</para>
    /// <para>大型空腔的最小水平半径（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cavern_min_radius_tiles")]
    public float CavernMinRadiusTiles { get; set; } = 10.0F;

    /// <summary>
    /// <para>Maximum horizontal radius of large caverns, in tiles.</para>
    /// <para>大型空腔的最大水平半径（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cavern_max_radius_tiles")]
    public float CavernMaxRadiusTiles { get; set; } = 20.0F;

    /// <summary>
    /// <para>Vertical radius of a cavern as a multiplier of its horizontal radius.</para>
    /// <para>空腔垂直半径相对于水平半径的倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cavern_height_scale")]
    public float CavernHeightScale { get; set; } = 0.7F;

    /// <summary>
    /// <para>Minimum depth for large caverns, in tiles below the surface.</para>
    /// <para>大型空腔的最小地表下深度（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cavern_min_depth_tiles")]
    public int CavernMinDepthTiles { get; set; } = 40;

    /// <summary>
    /// <para>Maximum depth for large caverns, in tiles below the surface.</para>
    /// <para>大型空腔的最大地表下深度（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cavern_max_depth_tiles")]
    public int CavernMaxDepthTiles { get; set; } = 300;

    /// <summary>
    /// <para>Radial wobble of cavern outlines in [0, 1]. Larger values make less circular rooms.</para>
    /// <para>空腔轮廓的径向扰动，范围 [0, 1]。数值越大越不规则。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cavern_wobble")]
    public float CavernWobble { get; set; } = 0.18F;

    /// <summary>
    /// <para>Ore chance multiplier on walls carved by a large cavern.</para>
    /// <para>大型空腔矿壁上的矿石概率倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cavern_ore_chance_multiplier")]
    public float CavernOreChanceMultiplier { get; set; } = 1.5F;

    /// <summary>
    /// <para>Tile placed on exposed cave walls as ore.</para>
    /// <para>裸露矿壁上放置的矿石瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("ore_tile")]
    public ResourceRef OreTile { get; set; } = new();

    /// <summary>
    /// <para>Chance in [0, 1] that an exposed wall cell becomes ore.</para>
    /// <para>裸露矿壁格转化为矿石的概率，范围 [0, 1]。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("ore_chance")]
    public float OreChance { get; set; } = 0.12F;

    /// <summary>
    /// <para>Minimum depth below the surface where ore may appear, in tiles.</para>
    /// <para>可能生成矿石的最小地表下深度（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("ore_min_depth_tiles")]
    public int OreMinDepthTiles { get; set; } = 25;

    /// <summary>
    /// <para>Maximum depth below the surface where ore may appear, in tiles.</para>
    /// <para>可能生成矿石的最大地表下深度（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("ore_max_depth_tiles")]
    public int OreMaxDepthTiles { get; set; } = 260;

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        if (!string.IsNullOrEmpty(OreTile.ResourceType) ||
            !string.IsNullOrEmpty(OreTile.ResourceId))
        {
            OreTile.RequesterPackId = selfPackId;
        }
    }
}
