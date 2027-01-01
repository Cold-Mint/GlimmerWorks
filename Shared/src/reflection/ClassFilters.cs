namespace GlimmerWorks.Shared.Reflection;

[Flags]
public enum ClassFilters
{
    None = 0,
    Abstract = 1 << 0,
    Interface = 1 << 1,
    Static = 1 << 2,
}