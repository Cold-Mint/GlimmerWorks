namespace GlimmerWorks.Engine.World;

[Flags]
public enum TileLayerType
{
    BackGroud = 1 << 0,
    BackgroundDecoration = 1 << 2,
    Ground = 1 << 3
}