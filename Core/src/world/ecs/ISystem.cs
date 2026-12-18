using GlimmerWorks.Core.World.Runtime;
namespace GlimmerWorks.Core.World.Ecs;

public interface ISystem
{
    /// <summary>
    /// <para>DependentComponents</para>
    /// <para>依赖那些类型的组建</para>
    /// </summary>
    /// <returns></returns>
    public IReadOnlyList<Type> DependentComponents { get; }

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
    }

    /// <summary>
    /// <para>OnDetach</para>
    /// <para>当世界销毁时调用。</para>
    /// </summary>
    public void OnDetach()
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
    public void OnActivateStatusChanged(bool activate);

    /// <summary>
    /// <para>OnTick</para>
    /// <para>当触发Tick时</para>
    /// </summary>
    /// <param name="deltaMs"></param>
    /// <param name="globalTick"></param>
    public void OnTick(long deltaMs, long globalTick);

}
