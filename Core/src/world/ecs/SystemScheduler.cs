using System.Reflection;
using GlimmerWorks.Core.Contexts;
using GlimmerWorks.Shared.Log;
using GlimmerWorks.Shared.Reflection;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.World.Ecs;

/// <summary>
/// <para>SystemScheduler</para>
/// <para>系统调度器。负责发现、创建并调度所有 <see cref="System"/> 实现。</para>
/// </summary>
public class SystemScheduler
{
    private readonly List<LoadedDimension> _loadedDimensions = [];

    /// <summary>
    /// <para>System List</para>
    /// <para>系统列表</para>
    /// </summary>
    private readonly List<System> _disabledSystemList = [];

    /// <summary>
    /// <para>Activated System List</para>
    /// <para>激活的系统列表</para>
    /// </summary>
    private readonly List<System> _activatedSystemList = [];

    private readonly Lock _sync = new();

    private WorldContext? _worldContext;

    /// <summary>
    /// <para>Get a snapshot of the activated systems. The tick thread may activate or deactivate systems while the render thread is enumerating.</para>
    /// <para>获取已激活系统的快照。Tick 线程可能在渲染线程枚举期间激活或停用系统。</para>
    /// </summary>
    internal IReadOnlyList<System> GetActivatedSystemList()
    {
        lock (_sync)
        {
            return _activatedSystemList.ToArray();
        }
    }

    /// <summary>
    /// <para>Whether a certain system is activated</para>
    /// <para>某个系统是否是激活的</para>
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public bool Activate<T>() where T : System
    {
        var type = typeof(T);
        lock (_sync)
        {
            foreach (var system in _activatedSystemList)
            {
                var systemType = system.GetType();
                if (systemType == type)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// <para>Scan the given assemblies for systems.</para>
    /// <para>扫描指定程序集，创建其中所有系统。</para>
    /// </summary>
    internal SystemScheduler(AppContext appContext)
    {
        var systemTypes = ReflectionHelper
            .Scan(appContext.Config.AssemblyWhiteList, ReflectionHelper.Create().AddTypeFilter<System>());
        foreach (var type in systemTypes)
        {
            var system = CreateSystem(type);
            if (system is null)
            {
                continue;
            }

            _disabledSystemList.Add(system);
            LogCat.Info($"Register system: {type.FullName ?? type.Name}");
        }

        SortSystems(_disabledSystemList);
        LogCat.Info($"System registration completed, total: {_disabledSystemList.Count}");
    }

    /// <summary>
    /// <para>Attach</para>
    /// <para>把世界上下文注入所有已注册的系统。</para>
    /// </summary>
    internal void Attach(WorldContext worldContext)
    {
        bool hasOldContext;
        lock (_sync)
        {
            if (ReferenceEquals(_worldContext, worldContext))
            {
                return;
            }

            hasOldContext = _worldContext != null;
        }

        if (hasOldContext)
        {
            DetachAll();
        }

        System[] disabledSystems;
        System[] activatedSystems;
        lock (_sync)
        {
            _worldContext = worldContext;
            disabledSystems = _disabledSystemList.ToArray();
            activatedSystems = _activatedSystemList.ToArray();
        }

        foreach (var system in disabledSystems)
        {
            system.OnAttach(worldContext);
        }

        foreach (var system in activatedSystems)
        {
            system.OnAttach(worldContext);
        }
    }

    /// <summary>
    /// <para>DetachAll</para>
    /// <para>通知所有系统世界上下文即将失效。</para>
    /// </summary>
    private void DetachAll()
    {
        System[] disabledSystems;
        System[] activatedSystems;
        lock (_sync)
        {
            disabledSystems = _disabledSystemList.ToArray();
            activatedSystems = _activatedSystemList.ToArray();
            _worldContext = null;
        }

        foreach (var system in disabledSystems)
        {
            system.OnDetach();
        }

        foreach (var system in activatedSystems)
        {
            system.OnDetach();
        }
    }

    /// <summary>
    /// <para>Create one system instance, logging and skipping types that cannot be instantiated.</para>
    /// <para>创建一个系统实例；无法实例化的类型会记录日志并跳过。</para>
    /// </summary>
    private static System? CreateSystem(Type type)
    {
        var typeName = type.FullName ?? type.Name;
        if (type.IsClass && type.GetConstructor(Type.EmptyTypes) is null)
        {
            LogCat.Error($"System has no public parameterless constructor: {typeName}");
            return null;
        }

        try
        {
            return Activator.CreateInstance(type) as System;
        }
        catch (Exception exception) when (exception is TargetInvocationException or MemberAccessException)
        {
            LogCat.Error($"Failed to create system {typeName}: {exception.Message}");
            return null;
        }
    }

    /// <summary>
    /// <para>
    /// Move systems between the disabled and activated lists according to their dependent components.
    /// A system is activated only when every dependent component type currently has at least one instance.
    /// </para>
    /// <para>
    /// 根据系统依赖的组件，在禁用列表和激活列表之间移动系统。
    /// 只有所有依赖组件类型当前都至少存在一个实例时，系统才会被激活。
    /// </para>
    /// </summary>
    public void NeedActivate(WorldContext worldContext)
    {
        bool needsAttach;
        lock (_sync)
        {
            needsAttach = !ReferenceEquals(_worldContext, worldContext);
        }

        if (needsAttach)
        {
            Attach(worldContext);
        }

        var activated = new List<System>();
        var deactivated = new List<System>();

        lock (_sync)
        {
            // Use an index loop instead of foreach because items are removed while iterating.
            // 遍历过程中会移除元素，所以使用索引循环而不是 foreach。
            for (var i = 0; i < _disabledSystemList.Count;)
            {
                var system = _disabledSystemList[i];
                if (!AreDependenciesSatisfied(system, worldContext))
                {
                    i++;
                    continue;
                }

                _disabledSystemList.RemoveAt(i);
                _activatedSystemList.Add(system);
                activated.Add(system);
            }

            for (var i = 0; i < _activatedSystemList.Count;)
            {
                var system = _activatedSystemList[i];
                if (AreDependenciesSatisfied(system, worldContext))
                {
                    i++;
                    continue;
                }

                _activatedSystemList.RemoveAt(i);
                _disabledSystemList.Add(system);
                deactivated.Add(system);
            }

            if (activated.Count > 0 || deactivated.Count > 0)
            {
                SortSystems(_disabledSystemList);
                SortSystems(_activatedSystemList);
            }
        }

        // Callbacks run outside the lock so they can safely query scheduler state.
        // 回调在锁外执行，避免回调中访问调度器状态时死锁。
        foreach (var system in activated)
        {
            LogCat.Info($"Activate system: {GetSystemName(system)}");
            system.OnActivateStatusChanged(true);
        }

        foreach (var system in deactivated)
        {
            LogCat.Info($"Disable system: {GetSystemName(system)}");
            system.OnActivateStatusChanged(false);
        }
    }

    /// <summary>
    /// <para>Sort systems by <see cref="System.Order"/> and then by full type name.</para>
    /// <para>按系统顺序和类型全名排序，保证 Tick、Draw 与 Input 的执行顺序稳定。</para>
    /// </summary>
    private static void SortSystems(List<System> systems)
    {
        systems.Sort(static (left, right) =>
        {
            var order = left.Order.CompareTo(right.Order);
            if (order != 0)
            {
                return order;
            }

            return string.Compare(left.GetType().FullName, right.GetType().FullName, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// <para>Whether every dependent component type of the system exists in the world.</para>
    /// <para>系统依赖的每种组件是否都存在于世界中。</para>
    /// </summary>
    private bool AreDependenciesSatisfied(System system, WorldContext worldContext)
    {
        var dependentComponents = system.GetDependentComponents();
        if (dependentComponents.Count == 0)
        {
            return true;
        }

        worldContext.Archive.ListLoadedDimensions(_loadedDimensions);
        return _loadedDimensions.Any(loadedDimension =>
            dependentComponents.All(dependentComponentType =>
                loadedDimension.EntityManager.CountComponents(dependentComponentType) > 0));
    }

    private static string GetSystemName(System system)
    {
        var type = system.GetType();
        return type.FullName ?? type.Name;
    }
}