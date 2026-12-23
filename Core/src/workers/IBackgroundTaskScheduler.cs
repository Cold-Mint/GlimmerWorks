using System.Threading.Channels;

namespace GlimmerWorks.Core.Workers;

/// <summary>
/// <para>Background task scheduler</para>
/// <para>后台任务调度器</para>
/// </summary>
public interface IBackgroundTaskScheduler
{
    /// <summary>
    /// <para>Set the channel writer</para>
    /// <para>设置通道写入者</para>
    /// </summary>
    /// <param name="channelWriter"></param>
    void SetChannelWriter(ChannelWriter<BackgroundTask> channelWriter);

    /// <summary>
    /// <para>AddTask</para>
    /// <para>添加任务</para>
    /// </summary>
    /// <param name="task"></param>
    void AddTask(BackgroundTask task);
}