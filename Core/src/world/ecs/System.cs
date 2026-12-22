using GlimmerWorks.Core.Contexts;

namespace GlimmerWorks.Core.World.Ecs;

/// <summary>
/// <para>For system classes that inherit from this class, if they are not under the Core assembly, then the class and the constructor must be declared as public.</para>
/// <para>继承自此类的系统类，如果不再Core程序集下，那么必须设置public修饰的类，和构造函数。</para>
/// </summary>
public abstract class System
{
    protected WorldContext? WorldContext { get; private set; }

    protected readonly List<Type> DependentComponents = new();

    /// <summary>
    /// <para>DependentComponents</para>
    /// <para>依赖那些类型的组建</para>
    /// </summary>
    /// <returns></returns>
    public IReadOnlyList<Type> GetDependentComponents()
    {
        return DependentComponents;
    }

    /// <summary>
    /// <para>Order</para>
    /// <para>系统的执行顺序。数值越小越先执行；相同顺序按类型全名排序。</para>
    /// </summary>
    public int Order => 0;

    /// <summary>
    /// <para>OnAttach</para>
    /// <para>当系统被创建并加入世界时调用，用于保存世界上下文。</para>
    /// </summary>
    /// <param name="worldContext"></param>
    public void OnAttach(WorldContext worldContext)
    {
        WorldContext = worldContext;
    }

    /// <summary>
    /// <para>OnDetach</para>
    /// <para>当世界销毁时调用。</para>
    /// </summary>
    public virtual void OnDetach()
    {
    }

    /// <summary>
    /// <para>OnActivateStatusChanged</para>
    /// <para>当系统的激活状态改变时调用。</para>
    /// </summary>
    /// <param name="activate">
    /// <para>true when the system was activated; false when it was disabled.</para>
    /// <para>true 表示系统被激活，false 表示系统被禁用。</para>
    /// </param>
    public virtual void OnActivateStatusChanged(bool activate)
    {
    }

    /// <summary>
    /// <para>OnTick</para>
    /// <para>当触发Tick时</para>
    /// </summary>
    /// <param name="deltaMs"></param>
    /// <param name="globalTick"></param>
    public abstract void OnTick(long deltaMs, long globalTick);
}