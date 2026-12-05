using System.Collections.Concurrent;

namespace GlimmerWorks.Game.Scene;

public enum StackType
{
    None,
    Push,
    Pop,
    Replace,
    Clear
}

public class SceneStackTask
{
    public BaseScene? Scene { get; init; }
    public StackType Type { get; init; }

    public int RequestCode { get; init; }
}

/// <summary>
/// SceneStack.
/// 场景栈。
/// </summary>
public class SceneStack
{
    private readonly Stack<BaseScene> _stack = new();

    /// <summary>
    /// <para>TopScene</para>
    /// <para>获取位于栈顶的场景</para>
    /// </summary>
    /// <returns></returns>
    public BaseScene? TopScene() => _stack.Count == 0 ? null : _stack.Peek();
    
    private readonly ConcurrentQueue<SceneStackTask> _tasks = new();

    public int Count => _stack.Count;

    /// <summary>
    /// <para>CanPop</para>
    /// <para>Whether there is a previous scene to return to.</para>
    /// <para>是否存在可返回的上一级场景。</para>
    /// </summary>
    public bool CanPop => _stack.Count > 1;

    /// <summary>
    /// <para>RequestPop</para>
    /// <para>Request to pop the top scene. Returns false at the root scene.</para>
    /// <para>请求弹出栈顶场景。位于根场景时返回 false。</para>
    /// </summary>
    /// <returns>
    /// <para>True when a pop task was queued.</para>
    /// <para>已加入弹出任务时返回 true。</para>
    /// </returns>
    public bool RequestPop()
    {
        if (!CanPop)
        {
            return false;
        }

        AddTask(new SceneStackTask { Type = StackType.Pop });
        return true;
    }

    /// <summary>
    /// <para>IsTopScene</para>
    /// <para>某个场景是否在栈顶</para>
    /// </summary>
    /// <param name="scene"></param>
    /// <returns></returns>
    public bool IsTopScene(BaseScene scene)
    {
        if (_stack.Count <= 0)
        {
            return false;
        }

        return _stack.Peek() == scene;
    }

    /// <summary>
    /// <para>ExecutePop</para>
    /// <para>执行Pop任务</para>
    /// </summary>
    private void ExecutePop()
    {
        if (_stack.Count <= 0)
        {
            return;
        }

        var top = _stack.Peek();
        var result = top.Result();
        var requestCode = top.RequestCode;
        top.OnPauseScene();
        top.OnDestroy();
        _stack.Pop();
        if (_stack.Count > 0)
        {
            var newTop = _stack.Peek();
            if (result != null)
            {
                newTop.OnResult(requestCode, result);
            }

            newTop.OnResumeScene();
        }
    }

    /// <summary>
    /// <para>ExecuteClear</para>
    /// <para>清理全部场景</para>
    /// </summary>
    private void ExecuteClear()
    {
        while (_stack.Count > 0)
        {
            var top = _stack.Peek();
            top.OnDestroy();
            _stack.Pop();
        }
    }

    /// <summary>
    /// <para>ExecuteReplace</para>
    /// <para>执行替换</para>
    /// </summary>
    /// <param name="sceneStackTask">
    ///<para>sceneStackTask</para>
    ///<para>场景栈任务</para>
    /// </param>
    private void ExecuteReplace(SceneStackTask sceneStackTask)
    {
        var scene = sceneStackTask.Scene;
        if (scene == null)
        {
            return;
        }

        if (_stack.Count <= 0)
        {
            return;
        }

        var top = _stack.Peek();
        top.OnPauseScene();
        top.OnDestroy();
        _stack.Pop();

        scene.RequestCode = sceneStackTask.RequestCode;
        scene.DoCreate();
        _stack.Push(scene);
        scene.OnResumeScene();
    }

    /// <summary>
    /// <para>ExecutePush</para>
    /// <para>执行Push</para>
    /// </summary>
    /// <param name="sceneStackTask">
    ///<para>sceneStackTask</para>
    ///<para>场景栈任务</para>
    /// </param>
    private void ExecutePush(SceneStackTask sceneStackTask)
    {
        var scene = sceneStackTask.Scene;
        if (scene == null)
        {
            return;
        }

        if (_stack.Count > 0)
        {
            _stack.Peek().OnPauseScene();
        }

        scene.RequestCode = sceneStackTask.RequestCode;
        scene.DoCreate();
        _stack.Push(scene);
        scene.OnResumeScene();
    }

    /// <summary>
    /// <para>ExecuteTaskQueue</para>
    /// <para>执行任务队列</para>
    /// </summary>
    public void ExecuteTaskQueue()
    {
        while (_tasks.TryDequeue(out var sceneStackTask))
        {
            switch (sceneStackTask.Type)
            {
                case StackType.Pop:
                    ExecutePop();
                    break;
                case StackType.Push:
                    ExecutePush(sceneStackTask);
                    break;
                case StackType.Replace:
                    ExecuteReplace(sceneStackTask);
                    break;
                case StackType.Clear:
                    ExecuteClear();
                    break;
                case StackType.None:
                default:
                    break;
            }
        }
    }

    public void AddTask(SceneStackTask sceneStackTask)
    {
        _tasks.Enqueue(sceneStackTask);
    }
}