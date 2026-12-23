using GlimmerWorks.Core.Workers;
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
        var appContext = new AppContext();
        try
        {
            var standardBackgroundTaskScheduler = new StandardBackgroundTaskScheduler();
            var testBackgroundTask = new TestBackgroundTask();
            standardBackgroundTaskScheduler.AddTask(testBackgroundTask);
            //Repeated addition should throw an exception.
            //重复添加应该抛出异常。
            Assert.Throws<InvalidOperationException>(() =>
            {
                standardBackgroundTaskScheduler.AddTask(testBackgroundTask);
            });
            appContext.BackgroundTaskWorker.SetScheduler(standardBackgroundTaskScheduler);
            await Task.Delay(3);
            Assert.True(testBackgroundTask.GetNumber() > 0);
        }
        finally
        {
            appContext.BackgroundTaskWorker.Stop();
        }
    }

    /// <summary>
    /// <para>When executing tasks, they should be executed in the order in which they were placed.</para>
    /// <para>执行任务时，应该按照放入的顺序执行。</para>
    /// </summary>
    [Fact]
    public async Task QueueExecute()
    {
        var appContext = new AppContext();
        try
        {
            var standardBackgroundTaskScheduler = new StandardBackgroundTaskScheduler();
            var result = new List<int>();
            var size = 10;
            for (var i = 0; i < size; i++)
            {
                var queueBackgroundTask = new QueueBackgroundTask(i);
                queueBackgroundTask.OnExecute += result.Add;
                standardBackgroundTaskScheduler.AddTask(queueBackgroundTask);
            }

            appContext.BackgroundTaskWorker.SetScheduler(standardBackgroundTaskScheduler);
            await Task.Delay(3);
            Assert.Equal(size, result.Count);
            for (var i = 0; i < size; i++)
            {
                Assert.Equal(i, result[i]);
            }
        }
        finally
        {
            appContext.BackgroundTaskWorker.Stop();
        }
    }

    /// <summary>
    /// <para>Cancel even-numbered tasks; canceled tasks should not be executed.</para>
    /// <para>将双数的任务取消，被取消的任务不应该被执行。</para>
    /// </summary>
    [Fact]
    public async Task QueueSingularExecute()
    {
        var appContext = new AppContext();
        try
        {
            var standardBackgroundTaskScheduler = new StandardBackgroundTaskScheduler();
            var result = new List<int>();
            var size = 10;
            for (var i = 0; i < size; i++)
            {
                var queueBackgroundTask = new QueueBackgroundTask(i);
                queueBackgroundTask.OnExecute += result.Add;
                if (i % 2 == 0)
                {
                    //even numbers
                    //双数
                    queueBackgroundTask.TaskStatus = BackgroundTaskStatus.Cancelled;
                    Assert.Throws<InvalidOperationException>(() =>
                    {
                        standardBackgroundTaskScheduler.AddTask(queueBackgroundTask);
                    });
                }
                else
                {
                    standardBackgroundTaskScheduler.AddTask(queueBackgroundTask);
                }
            }

            appContext.BackgroundTaskWorker.SetScheduler(standardBackgroundTaskScheduler);
            await Task.Delay(3);
            Assert.Equal(size / 2, result.Count);
            for (var i = 0; i < size; i++)
            {
                if (i % 2 == 1)
                {
                    Assert.Equal(i, result[i / 2]);
                }
            }
        }
        finally
        {
            appContext.BackgroundTaskWorker.Stop();
        }
    }

    /// <summary>
    /// <para>The queue is executed from high score to low score</para>
    /// <para>队列按照高得分到低得分执行</para>
    /// </summary>
    [Fact]
    public async Task QueuePriorityExecute()
    {
        var appContext = new AppContext();
        try
        {
            var standardBackgroundTaskScheduler = new StandardBackgroundTaskScheduler();
            var result = new List<int>();
            var size = 10;
            for (var i = 0; i < size; i++)
            {
                var queueBackgroundTask = new QueueBackgroundTask(i);
                queueBackgroundTask.OnExecute += result.Add;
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

                standardBackgroundTaskScheduler.AddTask(queueBackgroundTask);
            }

            appContext.BackgroundTaskWorker.SetScheduler(standardBackgroundTaskScheduler);
            await Task.Delay(3);
            Assert.Equal(size, result.Count);
            int[] expected = [3, 4, 5, 6, 7, 8, 9, 0, 1, 2];
            for (var i = 0; i < size; i++)
            {
                Assert.Equal(expected[i], result[i]);
            }
        }
        finally
        {
            appContext.BackgroundTaskWorker.Stop();
        }
    }
}