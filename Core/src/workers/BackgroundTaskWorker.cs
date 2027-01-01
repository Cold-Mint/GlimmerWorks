using System.Threading.Channels;
using GlimmerWorks.Shared.Log;

namespace GlimmerWorks.Core.Workers;

/// <summary>
/// <para>Background worker</para>
/// <para>后台工作线程</para>
/// </summary>
public class BackgroundTaskWorker
{
    //Create a channel with no upper limit.
    //创建一个没有上限的通道。
    private readonly Channel<BackgroundTask> _channel = Channel.CreateUnbounded<BackgroundTask>();
    private Thread? _thread;
    private bool _stop;
    private IBackgroundTaskScheduler? _backgroundTaskScheduler;


    public IBackgroundTaskScheduler? BackgroundTaskScheduler => _backgroundTaskScheduler;

    /// <summary>
    /// <para>SetScheduler</para>
    /// <para>设置调度器</para>
    /// </summary>
    /// <param name="scheduler"></param>
    public void SetScheduler(IBackgroundTaskScheduler scheduler)
    {
        if (_thread == null)
        {
            scheduler.SetChannelWriter(_channel.Writer);
            _backgroundTaskScheduler = scheduler;
            _thread = new Thread(DoWork)
            {
                Name = "BackgroundTaskThread"
            };
            _thread.Start();
        }
        else
        {
            throw new InvalidOperationException("BackgroundTaskWorker.SetScheduler() called more than once");
        }
    }

    /// <summary>
    /// <para>Stop</para>
    /// <para>停止</para>
    /// </summary>
    public void Stop()
    {
        if (_stop)
        {
            return;
        }

        _channel.Writer.Complete();
        _stop = true;
    }

    private void DoWork()
    {
        //Here, it is only executed when there is a task.
        //这里只管有任务时执行。
        foreach (var backgroundTask in _channel.Reader.ReadAllAsync().ToBlockingEnumerable())
        {
            try
            {
                if (backgroundTask.TaskStatus != BackgroundTaskStatus.Cancelled)
                {
                    backgroundTask.TaskStatus = BackgroundTaskStatus.Running;
                    backgroundTask.TaskStatus = backgroundTask.Execute() ? BackgroundTaskStatus.Completed : BackgroundTaskStatus.Failed;
                }
            }
            catch (Exception e)
            {
                backgroundTask.TaskStatus = BackgroundTaskStatus.Failed;
                LogCat.Error(e.ToString());
            }
        }
    }
}