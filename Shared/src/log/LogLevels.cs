namespace GlimmerWorks.Shared.Log;

/// <summary>
/// Log level; smaller values are more verbose.
/// 日志级别，值越小越详细。
/// </summary>
[Flags]
public enum LogLevels
{
    Debug = 1 << 0,
    Info = 1 << 1,
    Warn = 1 << 2,
    Error = 1 << 3
}