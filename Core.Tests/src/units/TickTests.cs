using GlimmerWorks.Core.Tick;
using Xunit;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.CoreTests.Units;

public class TickTests
{
    /// <summary>
    /// <para>An exception should be thrown if no scheduler is set.</para>
    /// <para>没有设置调度器应该抛出异常。</para>
    /// </summary>
    [Fact]
    public void NoSchedulerStartBeThrow()
    {
        var appContext = new AppContext();
        Assert.Throws<InvalidOperationException>(() => appContext.GameTick.Start());
    }

    /// <summary>
    /// <para>NoSchedulerBeStopThrow</para>
    /// <para>没有设置调度器结束应该抛出异常</para>
    /// </summary>
    [Fact]
    public void NoSchedulerBeStopThrow()
    {
        var appContext = new AppContext();
        Assert.Throws<InvalidOperationException>(() => appContext.GameTick.Stop());
    }

    /// <summary>
    /// <para>Tick should automatically increase</para>
    /// <para>Tick应该自动增加</para>
    /// </summary>
    [Fact]
    public async Task TickCanAdd()
    {
        var appContext = new AppContext();
        var scheduler = new StandardTickScheduler(appContext.Config.TicksPerSecond);
        var ticked = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
        appContext.GameTick.SetTickScheduler(scheduler);
        appContext.GameTick.OnTick += (_, currentTick) =>
        {
            if (currentTick >= 2)
            {
                ticked.TrySetResult(currentTick);
            }
        };
        appContext.GameTick.Start();
        try
        {
            var currentTick = await ticked.Task.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.True(currentTick >= 2);
        }
        finally
        {
            appContext.GameTick.Stop();
        }
    }
}