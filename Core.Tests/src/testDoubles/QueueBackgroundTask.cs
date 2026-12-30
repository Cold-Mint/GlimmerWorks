using GlimmerWorks.Core.Workers;

namespace GlimmerWorks.CoreTests.TestDoubles;

/// <summary>
/// <para>QueueBackgroundTask</para>
/// <para>队列任务测试</para>
/// </summary>
/// <param name="index"></param>
public class QueueBackgroundTask(int index) : BackgroundTask
{
    public Action<int>? OnExecute { get; set; }

    public int Score { get; set; }

    public override int GetScore()
    {
        return Score;
    }

    public override bool Execute()
    {
        OnExecute?.Invoke(index);
        return true;
    }
}