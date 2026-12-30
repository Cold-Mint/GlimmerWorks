namespace GlimmerWorks.Core.Reflection;

[Flags]
public enum ClassFilter
{
    None = 0,
    Abstract = 1 << 0,
    Interface = 1 << 1,
    Static = 1 << 2,
}