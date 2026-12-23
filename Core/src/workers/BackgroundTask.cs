namespace GlimmerWorks.Core.Workers;

/// <summary>
/// <para>BackgroundTask</para>
/// <para>后台任务</para>
/// </summary>
public abstract class BackgroundTask
{
    public BackgroundTaskStatus TaskStatus
    {
        get;
        set
        {
            if (field == value)
            {
                //It won’t trigger if the status hasn’t changed
                //状态没变就不触发
                return;
            }

            field = value;
            OnTaskStatusChanged?.Invoke(this, value);
        }
    } = BackgroundTaskStatus.Init;

    /// <summary>
    /// <para>Get the score of the task</para>
    /// <para>获取任务的得分</para>
    /// </summary>
    /// <remarks>
    ///<para>The task scheduler will prioritize executing the task with the highest score</para>
    ///<para>任务调度器会优先执行最高分的任务</para>
    /// </remarks>
    /// <returns></returns>
    public virtual int GetScore()
    {
        return 0;
    }

    /// <summary>
    /// <para>OnTaskStatusChanged</para>
    /// <para>当任务状态改变</para>
    /// </summary>
    public Action<BackgroundTask, BackgroundTaskStatus>? OnTaskStatusChanged { get; set; }


    public abstract void Execute();
}