namespace GlimmerWorks.Core.World.Ecs;

/// <summary>
/// <para>TileLayerType</para>
/// <para>瓦片图层类型</para>
/// </summary>
[Flags]
public enum TileLayerType
{
    BackGround = 1 << 0,
    BackGroundDecorate = 1 << 1,
    Ground = 1 << 2
}