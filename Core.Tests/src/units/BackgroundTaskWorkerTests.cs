using GlimmerWorks.Core.Workers;
using GlimmerWorks.CoreTests.TestDoubles;
using Xunit;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.CoreTests.Units;

/// <summary>
/// <para>BackgroundTaskWorkerTests</para>
/// <para>后台任务测试</para>
/// </summary>
public class BackgroundTaskWorkerTests
{
    /// <summary>
    /// <para></para>
    /// <para>Tasks can be added, and they will be executed.</para>
    /// <para>可以添加任务，并且任务会执行</para>
    /// </summary>
    [Fact]
    public async Task CanAddTask()
    {
        var testBackgroundTask = new TestBackgroundTask();
        await RunWorkerAsync(scheduler =>
        {
            scheduler.AddTask(testBackgroundTask);
            //Repeated addition should throw an exception.
            //重复添加应该抛出异常。
            Assert.Throws<InvalidOperationException>(() =>
            {
                scheduler.AddTask(testBackgroundTask);
            });
        }, () =>
        {
            Assert.True(testBackgroundTask.GetNumber() > 0);
        });
    }

    /// <summary>
    /// <para>When executing tasks, they should be executed in the order in which they were placed.</para>
    /// <para>执行任务时，应该按照放入的顺序执行。</para>
    /// </summary>
    [Fact]
    public async Task QueueExecute()
    {
        var result = new List<int>();
        var size = 10;
        await RunWorkerAsync(scheduler =>
        {
            for (var i = 0; i < size; i++)
            {
                scheduler.AddTask(CreateQueueTask(i, result));
            }
        }, () =>
        {
            Assert.Equal(size, result.Count);
            for (var i = 0; i < size; i++)
            {
                Assert.Equal(i, result[i]);
            }
        });
    }

    /// <summary>
    /// <para>Cancel even-numbered tasks; canceled tasks should not be executed.</para>
    /// <para>将双数的任务取消，被取消的任务不应该被执行。</para>
    /// </summary>
    [Fact]
    public async Task QueueSingularExecute()
    {
        var result = new List<int>();
        var size = 10;
        await RunWorkerAsync(scheduler =>
        {
            for (var i = 0; i < size; i++)
            {
                var queueBackgroundTask = CreateQueueTask(i, result);
                if (i % 2 == 0)
                {
                    //even numbers
                    //双数
                    queueBackgroundTask.TaskStatus = BackgroundTaskStatus.Cancelled;
                    Assert.Throws<InvalidOperationException>(() =>
                    {
                        scheduler.AddTask(queueBackgroundTask);
                    });
                }
                else
                {
                    scheduler.AddTask(queueBackgroundTask);
                }
            }
        }, () =>
        {
            Assert.Equal(size / 2, result.Count);
            for (var i = 0; i < size; i++)
            {
                if (i % 2 == 1)
                {
                    Assert.Equal(i, result[i / 2]);
                }
            }
        });
    }

    /// <summary>
    /// <para>The queue is executed from high score to low score</para>
    /// <para>队列按照高得分到低得分执行</para>
    /// </summary>
    [Fact]
    public async Task QueuePriorityExecute()
    {
        var result = new List<int>();
        var size = 10;
        await RunWorkerAsync(scheduler =>
        {
            for (var i = 0; i < size; i++)
            {
                var queueBackgroundTask = CreateQueueTask(i, result);
                if (i < 3)
                {
                    //Low
                    //低
                    queueBackgroundTask.Score = -10;
                }
                else if (i is >= 3 and < 5)
                {
                    //High
                    //高
                    queueBackgroundTask.Score = 10;
                }
                else
                {
                    //Normal
                    //平常
                    queueBackgroundTask.Score = 0;
                }

                scheduler.AddTask(queueBackgroundTask);
            }
        }, () =>
        {
            Assert.Equal(size, result.Count);
            int[] expected = [3, 4, 5, 6, 7, 8, 9, 0, 1, 2];
            for (var i = 0; i < size; i++)
            {
                Assert.Equal(expected[i], result[i]);
            }
        });
    }

    /// <summary>
    /// <para>Create a queue task that records its execution index</para>
    /// <para>创建一个记录执行序号的队列任务</para>
    /// </summary>
    /// <param name="index"></param>
    /// <param name="result"></param>
    /// <returns></returns>
    private static QueueBackgroundTask CreateQueueTask(int index, List<int> result)
    {
        var queueBackgroundTask = new QueueBackgroundTask(index);
        queueBackgroundTask.OnExecute += result.Add;
        return queueBackgroundTask;
    }

    /// <summary>
    /// <para>Run the background task worker with a configured scheduler</para>
    /// <para>使用配置好的调度器运行后台任务工作线程</para>
    /// </summary>
    /// <param name="configure"></param>
    /// <param name="verify"></param>
    private static async Task RunWorkerAsync(
        Action<StandardBackgroundTaskScheduler> configure,
        Action verify)
    {
        var appContext = new AppContext();
        try
        {
            var standardBackgroundTaskScheduler = new StandardBackgroundTaskScheduler();
            configure(standardBackgroundTaskScheduler);
            appContext.BackgroundTaskWorker.SetScheduler(standardBackgroundTaskScheduler);
            await Task.Delay(3);
            verify();
        }
        finally
        {
            appContext.BackgroundTaskWorker.Stop();
        }
    }
}
