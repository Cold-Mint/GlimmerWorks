using System.Threading.Channels;

namespace GlimmerWorks.Core.Workers;

/// <summary>
/// <para>BackgroundTaskScheduler</para>
/// <para>后台任务调度器</para>
/// </summary>
public class StandardBackgroundTaskScheduler : IBackgroundTaskScheduler
{
    private readonly List<BackgroundTask> _tasks = new();
    private readonly Lock _sync = new();

    private ChannelWriter<BackgroundTask>? _channelWriter;

    //Submitted, but not yet completed tasks.
    //已投递，但尚未完成的任务。
    private BackgroundTask? _pendingCompletionTask;

    /// <summary>
    /// <para>TryPushNextTask</para>
    /// <para>尝试投递下一个任务</para>
    /// </summary>
    private void TryPushNextTask()
    {
        if (_channelWriter == null || _pendingCompletionTask != null)
        {
            return;
        }

        var nextTask = GetNextTask();
        if (nextTask == null)
        {
            return;
        }

        if (_channelWriter.TryWrite(nextTask))
        {
            nextTask.TaskStatus = BackgroundTaskStatus.Pushed;
            _pendingCompletionTask = nextTask;
        }
        else
        {
            _pendingCompletionTask = null;
        }
    }

    /// <summary>
    /// <para>Get the next task</para>
    /// <para>获取下一个任务</para>
    /// </summary>
    /// <returns></returns>
    private BackgroundTask? GetNextTask()
    {
        lock (_sync)
        {
            if (_tasks.Count == 0)
            {
                return null;
            }

            var nextTask = _tasks[0];
            int maxScore = int.MinValue;
            for (var i = 0; i < _tasks.Count; i++)
            {
                var score = _tasks[i].GetScore();
                if (score > maxScore)
                {
                    maxScore = score;
                    nextTask = _tasks[i];
                }
            }

            return nextTask;
        }
    }

    private void OnTaskStatusChanged(BackgroundTask backgroundTask, BackgroundTaskStatus backgroundTaskStatus)
    {
        if (backgroundTaskStatus is BackgroundTaskStatus.Completed or BackgroundTaskStatus.Cancelled
            or BackgroundTaskStatus.Failed)
        {
            backgroundTask.OnTaskStatusChanged -= OnTaskStatusChanged;
            lock (_sync)
            {
                _tasks.Remove(backgroundTask);
            }

            if (backgroundTask == _pendingCompletionTask)
            {
                _pendingCompletionTask = null;
                TryPushNextTask();
            }
        }
    }

    public void SetChannelWriter(ChannelWriter<BackgroundTask> channelWriter)
    {
        _channelWriter = channelWriter;
        TryPushNextTask();
    }

    /// <summary>
    /// <para>AddTask</para>
    /// <para>添加任务</para>
    /// </summary>
    /// <param name="task"></param>
    public void AddTask(BackgroundTask task)
    {
        if (task.TaskStatus != BackgroundTaskStatus.Init)
        {
            throw new InvalidOperationException("Tasks must be initialized before adding tasks");
        }

        task.TaskStatus = BackgroundTaskStatus.Wait;
        task.OnTaskStatusChanged += OnTaskStatusChanged;
        lock (_sync)
        {
            _tasks.Add(task);
        }

        TryPushNextTask();
    }
}