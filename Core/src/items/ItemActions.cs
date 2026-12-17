namespace GlimmerWorks.Core.Items;

[Flags]
public enum ItemActions
{
    Main = 1 << 0,
    Secondary = 1 << 1
}