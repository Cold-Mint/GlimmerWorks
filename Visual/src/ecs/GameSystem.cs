using GlimmerWorks.Core.World;
using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Visual.Graphics.Rendering;
using GlimmerWorks.Visual.World;
using SDL3;

namespace GlimmerWorks.Visual.Ecs;

public abstract class GameSystem : ISystem
{
    /// <summary>
    /// <para>The world this system is attached to.</para>
    /// <para>当前系统所附加的世界上下文。</para>
    /// </summary>
    protected WorldContext World { get; private set; } = null!;

    /// <summary>
    /// <para>The game world context.</para>
    /// <para>游戏世界上下文。</para>
    /// </summary>
    protected GameWorldContext GameWorld => (GameWorldContext)World;

    /// <summary>
    /// <para>The game application context.</para>
    /// <para>游戏应用上下文。</para>
    /// </summary>
    protected GameAppContext AppContext => (GameAppContext)World.AppContext;

    /// <summary>
    /// <para>The entity manager of the current world.</para>
    /// <para>当前世界的实体管理器。</para>
    /// </summary>
    protected EntityManager Entities => World.EntityManager;

    public virtual int Order => 0;

    public virtual bool Input(SDL.Event sdlEvent)
    {
        return false;
    }

    public virtual IReadOnlyList<Type> DependentComponents { get; } = [];

    public virtual void OnAttach(WorldContext worldContext)
    {
        World = worldContext;
    }

    public virtual void OnDraw(Renderer2D renderer)
    {
    }

    public virtual void OnActivateStatusChanged(bool activate)
    {
    }

    public virtual void OnTick(long deltaMs, long globalTick)
    {
    }
}
