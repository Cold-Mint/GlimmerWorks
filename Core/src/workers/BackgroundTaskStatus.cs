namespace GlimmerWorks.Core.Workers;

/// <summary>
/// <para>BackgroundTaskStatus</para>
/// <para>任务状态</para>
/// </summary>
public enum BackgroundTaskStatus
{
    /// <summary>
    /// <para>Init</para>
    /// <para>初始化</para>
    /// </summary>
    Init,
    
    /// <summary>
    /// <para>Wait to be pushed into the channel</para>
    /// <para>等待推送到通道内</para>
    /// </summary>
    Wait,

    /// <summary>
    /// <para>Pushed into the channel</para>
    /// <para>已推送到通道内</para>
    /// </summary>
    Pushed,

    /// <summary>
    /// <para>Running</para>
    /// <para>运行中</para>
    /// </summary>
    Running,

    /// <summary>
    /// <para>Completed</para>
    /// <para>完成</para>
    /// </summary>
    Completed,
    
    /// <summary>
    /// <para>Execution failed</para>
    /// <para>执行失败</para>
    /// </summary>
    Failed,

    /// <summary>
    /// <para>Cancelled</para>
    /// <para>已取消</para>
    /// </summary>
    Cancelled
}