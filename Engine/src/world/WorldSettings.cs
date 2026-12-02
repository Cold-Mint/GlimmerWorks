namespace GlimmerWorks.Engine.World;

/// <summary>
/// <para>WorldSettings</para>
/// <para>世界设置</para>
/// </summary>
public class WorldSettings
{
    /// <summary>
    /// <para>WorldName</para>
    /// <para>世界名称</para>
    /// </summary>
    public string WorldName { get; set; } = string.Empty;

    /// <summary>
    /// <para>Seed</para>
    /// <para>种子</para>
    /// </summary>
    public int Seed { get; set; }

    /// <summary>
    /// <para>Total world width in tiles. The world is centered on X = 0, so valid X
    /// coordinates are <c>[-Width / 2, Width / 2)</c>.</para>
    /// <para>世界总宽度（瓦片数）。世界以 X = 0 为中心，因此有效 X 坐标范围为
    /// <c>[-Width / 2, Width / 2)</c>。</para>
    /// </summary>
    public int Width { get; set; } = 120000;

    /// <summary>
    /// <para>World height in tiles. Valid Y coordinates are <c>[0, Height)</c>.</para>
    /// <para>世界高度（瓦片数）。有效 Y 坐标范围为 <c>[0, Height)</c>。</para>
    /// </summary>
    public int Height { get; set; } = 512;
}